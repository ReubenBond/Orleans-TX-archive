using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    enum TransactionState
    {
        Started = 0,
        PendingDependency,
        Validating,
        Validated,
        Committed,
        Checkpointed,
        Aborted
    };

    public class TransactionManager : ITransactionManager
    {
        private TransactionsConfiguration config;

        private TransactionLog log;
        private SemaphoreSlim startLock;

        private long nextTransactionId;
        private long maxAllocatedTransactionId;
        private Thread allocationThread;
        private AutoResetEvent allocationEvent;

        // Index of transactions we started.
        private ConcurrentDictionary<long, Transaction> transactionsTable;

        private ConcurrentDictionary<ITransactionalGrain, GrainVersion> grainVersionTable;

        private ConcurrentQueue<Transaction> validatingTransactionsQueue;
        private Thread validatorThread;
        private AutoResetEvent validationEvent;

        private ConcurrentQueue<Tuple<CommitRecord, Transaction>> groupCommitQueue;
        private Thread commitThread;
        private AutoResetEvent commitEvent;

        // Queue of committed transactions in commit order
        private ConcurrentQueue<Transaction> checkpointQueue;
        private Thread checkpointThread;
        private AutoResetEvent checkpointEvent;

        // Queue of in progress transactions in TransactionId order. Used for GC
        private ConcurrentQueue<Transaction> activeTransactionsQueue;

        private Timer gcTimer;

        public TransactionManager(TransactionsConfiguration config)
        {
            this.config = config;

            if (config.LogType == TransactionsConfiguration.TransactionLogType.AzureTable)
            {
                log = new AzureTransactionLog(config.DataConnectionString, "OrleansTransactions", config.ClearLogOnStartup);
            }
            else
            {
                log = new MemoryTransactionLog();
            }

            startLock = new SemaphoreSlim(0);

            grainVersionTable = new ConcurrentDictionary<ITransactionalGrain, GrainVersion>(2, 1000000);
            transactionsTable = new ConcurrentDictionary<long, Transaction>(2, 1000000);
            groupCommitQueue = new ConcurrentQueue<Tuple<CommitRecord, Transaction>>();
            activeTransactionsQueue = new ConcurrentQueue<Transaction>();
            validatingTransactionsQueue = new ConcurrentQueue<Transaction>();
            checkpointQueue = new ConcurrentQueue<Transaction>();

            allocationEvent = new AutoResetEvent(true);
            validationEvent = new AutoResetEvent(false);
            commitEvent = new AutoResetEvent(false);
            checkpointEvent = new AutoResetEvent(false);

            validatorThread = new Thread(Validate);
            commitThread = new Thread(GroupCommit);
            checkpointThread = new Thread(Checkpoint);
            allocationThread = new Thread(AllocateTransactionId);

            gcTimer = new Timer(GC);
            
        }

        #region ITransactionManager
        public void Start()
        {
            log.Initialize();
            CommitRecord record = log.GetFirstCommitRecord().Result;
            while (record != null)
            {
                Transaction tx = new Transaction(record.TransactionId) 
                { 
                    State = TransactionState.Committed,
                    LSN = record.LSN
                };

                transactionsTable[record.TransactionId] = tx;
                checkpointQueue.Enqueue(tx);

                record = log.GetNextCommitRecord().Result;
            }

            log.EndRecovery();
            maxAllocatedTransactionId = log.GetStartRecord();
            nextTransactionId = maxAllocatedTransactionId;

            commitThread.Start();
            validatorThread.Start();
            checkpointThread.Start();
            allocationThread.Start();

            gcTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));
        }

        public long StartTransaction(TimeSpan timeout)
        {
            startLock.Wait();

            var transactionId = Interlocked.Increment(ref nextTransactionId);

            Transaction tx = new Transaction(transactionId)
            {
                State = TransactionState.Started,
                ExpirationTime = DateTime.Now.Ticks + timeout.Ticks,
                Completion = new TaskCompletionSource<bool>()
            };

            transactionsTable[transactionId] = tx;
            activeTransactionsQueue.Enqueue(tx);

            if (maxAllocatedTransactionId - transactionId <= config.AvailableTransactionIdThreshold)
            {
                // Signal the allocation thread to preallocate more IDs.
                allocationEvent.Set();
            }

            return tx.TransactionId;
        }

        public void AbortTransaction(long transactionId, string reason)
        {
            Transaction tx;
            if (transactionsTable.TryGetValue(transactionId, out tx))
            {
                bool justAborted = false;
                lock (tx)
                {
                    if (tx.State == TransactionState.Started ||
                        tx.State == TransactionState.PendingDependency)
                    {
                        tx.State = TransactionState.Aborted;
                        justAborted = true;
                    }
                }

                if (justAborted)
                {
                    foreach (var waiting in tx.WaitingTransactions)
                    {
                        AbortTransaction(waiting.Info.TransactionId, "Cascading Abort");
                    }

                    tx.Completion.SetException(new OrleansTransactionAbortedException());
                }
            }
        }

        public Task CommitTransaction(TransactionInfo transactionInfo)
        {
            Transaction tx;
            if (transactionsTable.TryGetValue(transactionInfo.TransactionId, out tx))
            {
                bool abort = false;
                bool pending = false;
                lock (tx)
                {
                    if (tx.State == TransactionState.Started)
                    {
                        tx.Info = transactionInfo;

                        // Check our dependent transactions.
                        // - If all dependent transactions committed, put in validating queue
                        // - If at least one dependent transaction aborted, abort
                        // - If at least one dependent transaction is still pending, put in 
                        //   pending queue
                        foreach (var dependentId in tx.Info.DependentTransactions)
                        {
                            Transaction dependentTx;
                            if (!transactionsTable.TryGetValue(dependentId, out dependentTx))
                            {
                                abort = true;
                                break;
                            }

                            // NOTE: the id of dependentTx has to be less than our TransactionId
                            // so we are acquiring the locks in proper order and there is no risk 
                            // of deadlock.
                            lock (dependentTx)
                            {
                                if (dependentTx.State == TransactionState.Aborted)
                                {
                                    abort = true;
                                    break;
                                }

                                if (dependentTx.State == TransactionState.Started ||
                                    dependentTx.State == TransactionState.PendingDependency ||
                                    dependentTx.State == TransactionState.Validating)
                                {
                                    pending = true;
                                    dependentTx.WaitingTransactions.Add(tx);
                                    tx.PendingCount++;
                                }
                            }
                        }

                        if (abort)
                        {
                            AbortTransaction(transactionInfo.TransactionId, "Cascading Abort");
                        }
                        else if (pending)
                        {
                            tx.State = TransactionState.PendingDependency;
                        }
                        else
                        {
                            tx.State = TransactionState.Validating;
                            validatingTransactionsQueue.Enqueue(tx);
                            validationEvent.Set();
                        }

                    }
                }

                return tx.Completion.Task;

            }
            else
            {
                if (transactionInfo.TransactionId > nextTransactionId)
                {
                    // TODO: this should never happen, must alert if this is seen.
                }

                // Don't have a record of the transaction any more so presumably it's aborted.
                throw new OrleansTransactionAbortedException();
            }
        }

        public long GetReadOnlyTransactionId()
        {
            long readId = GetSmallestActiveTransactionId();
            if (readId > 0)
            {
                readId--; 
            }
            return readId;
        }

        #endregion

        private void Validate()
        {
            while (true)
            {
                Transaction tx = null;
                while (validatingTransactionsQueue.TryDequeue(out tx))
                {
                    var transactionInfo = tx.Info;
                    bool passedValidation = true;

                    foreach (var grain in transactionInfo.ReadSet.Keys)
                    {
                        var transactionGrainVersion = transactionInfo.ReadSet[grain];
                        GrainVersion tableGrainVersion = null;
                        if (grainVersionTable.TryGetValue(grain, out tableGrainVersion))
                        {
                            var grainWriteVersion = tableGrainVersion.Writes.Last;
                            while (grainWriteVersion != null)
                            {
                                if (grainWriteVersion.Value.TransactionId > tx.TransactionId)
                                {
                                    grainWriteVersion = grainWriteVersion.Previous;
                                    continue;
                                }

                                if (grainWriteVersion.Value.TransactionId != transactionGrainVersion.TransactionId ||
                                    grainWriteVersion.Value.WriteCount != transactionGrainVersion.WriteCount)
                                {
                                    passedValidation = false;
                                }

                                break;
                            }
                        }

                        // NOTE: If we do not find a grain version in the table we can safely assume the version read 
                        // was the last committed version.
                    }

                    // Create the commit record here so we can fill it while iterating through the WriteSet
                    // to avoid having to iterator through the WriteSet twice.
                    CommitRecord commitRecord = CommitRecordPool.GetRecord();
                    commitRecord.TransactionId = tx.TransactionId;

                    // Validate anti-dependencies (write after read).
                    foreach (var grain in transactionInfo.WriteSet.Keys)
                    {
                        GrainVersion tableGrainVersion = null;
                        if (grainVersionTable.TryGetValue(grain, out tableGrainVersion) &&
                            tableGrainVersion.Read > transactionInfo.TransactionId)
                        {
                            passedValidation = false;
                            break;
                        }
                        commitRecord.Grains.Add(grain);
                    }


                    if (!passedValidation)
                    {
                        // Concurrency control check failed, abort
                        lock (tx)
                        {
                            tx.State = TransactionState.Aborted;
                        }

                        foreach (var waiting in tx.WaitingTransactions)
                        {
                            AbortTransaction(waiting.Info.TransactionId, "Cascading Abort");
                        }

                        tx.Completion.SetException(new OrleansTransactionAbortedException());

                        CommitRecordPool.ReturnRecord(commitRecord);

                        continue;
                    }

                    // Treat as committed, apply fast commit
                    foreach (var grain in transactionInfo.ReadSet.Keys)
                    {
                        GrainVersion updatedVersion = null;
                        if (!grainVersionTable.TryGetValue(grain, out updatedVersion))
                        {
                            updatedVersion = new GrainVersion();
                        }

                        if (updatedVersion.Read < transactionInfo.TransactionId)
                        {
                            lock (updatedVersion)
                            {
                                // lock is to protect against concurrent read from GC timer
                                updatedVersion.Read = transactionInfo.TransactionId;
                            }

                            grainVersionTable[grain] = updatedVersion;
                        }
                    }

                    foreach (var grain in transactionInfo.WriteSet.Keys)
                    {
                        GrainVersion updatedVersion = null;
                        if (!grainVersionTable.TryGetValue(grain, out updatedVersion))
                        {
                            updatedVersion = new GrainVersion();
                        }

                        WriteVersion wv;
                        wv.TransactionId = transactionInfo.TransactionId;
                        wv.WriteCount = transactionInfo.WriteSet[grain];

                        lock (updatedVersion)
                        {
                            // lock is to protect against concurrent read from GC timer
                            updatedVersion.Writes.AddLast(wv);
                        }

                        grainVersionTable[grain] = updatedVersion;
                    }

                    lock (tx)
                    {
                        tx.State = TransactionState.Validated;
                    }

                    groupCommitQueue.Enqueue(new Tuple<CommitRecord, Transaction>(commitRecord, tx));
                    commitEvent.Set();

                    // We don't need to hold the transaction lock any more to access
                    // the WaitingTransactions queue, since nothing can be added to it
                    // after this point.
                    // Note: this code can be moved to a separate step in the pipeline
                    // if/when need be.
                    foreach (var waiting in tx.WaitingTransactions)
                    {
                        lock (waiting)
                        {
                            if (waiting.State != TransactionState.Aborted)
                            {
                                Debug.Assert(waiting.State == TransactionState.PendingDependency);
                                Debug.Assert(waiting.PendingCount > 0);

                                waiting.PendingCount--;

                                if (waiting.PendingCount == 0)
                                {
                                    waiting.State = TransactionState.Validating;
                                    validatingTransactionsQueue.Enqueue(waiting);
                                    // Don't really need to set the event as the queue won't be empty
                                    validationEvent.Set();

                                }
                            }
                        }
                    }

                }

                validationEvent.WaitOne();
            }
        }

        private void GroupCommit()
        {
            while (true)
            {
                commitEvent.WaitOne();

                int batchSize = groupCommitQueue.Count;
                List<CommitRecord> records = new List<CommitRecord>(batchSize);
                List<Transaction> transactions = new List<Transaction>(batchSize);
                while (batchSize > 0)
                {
                    Tuple<CommitRecord, Transaction> t;
                    groupCommitQueue.TryDequeue(out t);
                    records.Add(t.Item1);
                    transactions.Add(t.Item2);
                    batchSize--;
                }

                // Failure to get an acknowledgment of the commits from the log (e.g. timeout exception)
                // will put the transactions in doubt. We crash and let this be handled in recovery.
                // TODO: handle other exceptions more gracefuly
                log.Append(records).Wait();

                foreach (var record in records)
                {
                    CommitRecordPool.ReturnRecord(record);
                }

                foreach (var transaction in transactions)
                {
                    lock (transaction)
                    {
                        transaction.State = TransactionState.Committed;
                    }
                    transaction.Completion.SetResult(true);
                    checkpointQueue.Enqueue(transaction);
                    checkpointEvent.Set();
                }
            }
        }

        private void Checkpoint()
        {
            Dictionary<ITransactionalGrain, long> grains = new Dictionary<ITransactionalGrain,long>();
            List<Transaction> transactions = new List<Transaction>();
            while (true)
            {
                // Maybe impose a max per batch to decrease latency?
                checkpointEvent.WaitOne();

                int batchSize = checkpointQueue.Count;
                long lsn = 0;
                grains.Clear();
                transactions.Clear();

                while (batchSize > 0)
                {
                    Transaction tx;
                    checkpointQueue.TryDequeue(out tx);
                    foreach (var grain in tx.Info.WriteSet.Keys)
                    {
                        grains[grain] = tx.Info.TransactionId;
                    }
                    lsn = tx.LSN;
                    transactions.Add(tx);
                    batchSize--;
                }

                Task[] tasks = new Task[grains.Count];
                int i = 0;
                foreach (var g in grains)
                {
                    tasks[i++] = g.Key.Commit(g.Value);
                }

                // Note: These waits can be moved to a separate step in the pipeline if need be.
                Task.WaitAll(tasks);

                foreach (var tx in transactions)
                {
                    tx.State = TransactionState.Checkpointed;
                    tx.CheckpointTransactionId = GetSmallestActiveTransactionId();
                }

                log.TruncateLog(lsn).Wait();
            }
        }

        private void GC(object args)
        {
            long inprogressTid = 0;
            Transaction inprogressTx = null;

            //
            // Timeout expired transactions
            //
            long now = DateTime.Now.Ticks;
            foreach (var txRecord in transactionsTable)
            {
                if (txRecord.Value.State == TransactionState.Started &&
                    txRecord.Value.ExpirationTime < now)
                {
                    AbortTransaction(txRecord.Key, "Timeout");
                }
            }

            //
            // Remove transactions at the front of the active queue
            //
            while (activeTransactionsQueue.TryPeek(out inprogressTx))
            {
                inprogressTid = inprogressTx.TransactionId;
                if (inprogressTx.State == TransactionState.Aborted ||
                    inprogressTx.State == TransactionState.Checkpointed)
                {
                    activeTransactionsQueue.TryDequeue(out inprogressTx);
                    inprogressTx = null;
                }
                else
                {
                    break;
                }
            }

            //
            // Cleanup grain versions that are no longer needed
            //
            if (inprogressTx != null)
            {
                var candidateRemovals = new List<ITransactionalGrain>();
                foreach (var g in grainVersionTable)
                {
                    bool writeCondition = (g.Value.Writes.Count == 0) || 
                                          (g.Value.Writes.Last.Value.TransactionId < inprogressTid);

                    if (g.Value.Read < inprogressTid && writeCondition)
                    {
                        candidateRemovals.Add(g.Key);
                    }
                }

                foreach (var g in candidateRemovals)
                {
                    var versionRecord = grainVersionTable[g];
                    lock (versionRecord)
                    {
                        bool writeCondition = (versionRecord.Writes.Count == 0) ||
                                              (versionRecord.Writes.Last.Value.TransactionId < inprogressTid);

                        if (versionRecord.Read < inprogressTid && writeCondition)
                        {
                            GrainVersion temp;
                            grainVersionTable.TryRemove(g, out temp);
                        }
                    }
                }
            }

            //
            // Remove transactions that we no longer need to keep a record of from transactions table.
            // a transaction is presumed to be aborted if we try to look it up and it does not exist in the
            // table.
            //
            foreach (var txRecord in transactionsTable)
            {
                if (txRecord.Value.State == TransactionState.Checkpointed)
                {
                    if (inprogressTx == null || txRecord.Value.CheckpointTransactionId < inprogressTid)
                    {
                        // The earliest active transaction started after this transaction was checkpointed
                        // so no in progress transaction is going to take a dependency on this transaction
                        // which means we can safely forget about it.
                        Transaction temp;
                        transactionsTable.TryRemove(txRecord.Key, out temp);
                    }
                }
            }

            //
            // Schedule next GC cycle
            //
            gcTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));

        }

        private void AllocateTransactionId(object args)
        {
            while (true)
            {
                allocationEvent.WaitOne();

                if (maxAllocatedTransactionId - nextTransactionId <= config.AvailableTransactionIdThreshold)
                {
                    var batchSize = config.TransactionIdAllocationBatchSize;
                    log.UpdateStartRecord(maxAllocatedTransactionId + batchSize).Wait();

                    maxAllocatedTransactionId += batchSize;
                    startLock.Release(batchSize);
                }
            }
        }

        private long GetSmallestActiveTransactionId()
        {
            // IMPORTANT: make sure the compiler does not rearrange the assignment to id
            // and the active queue peek!
            long id = nextTransactionId;
            Transaction tx;
            if (activeTransactionsQueue.TryPeek(out tx))
            {
                id = tx.TransactionId;
            }
            return id;
        }

    }
}
