using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Orleans.Concurrency;
using Orleans.Runtime;

namespace Orleans.Transactions
{
    enum TransactionState
    {
        Started = 0,
        PendingDependency,
        Validated,
        Committed,
        Checkpointed,
        Aborted,
        Unknown
    };

    public abstract class TransactionManagerBase : ITransactionManager, IDisposable
    {
        private const int MaxCheckpointBatchSize = 200;
        private readonly TransactionsConfiguration config;

        private readonly TransactionLog transactionLog;

        private readonly ActiveTransactionsTracker activeTransactionsTracker;

        // Index of transactions by transactionId.
        private readonly ConcurrentDictionary<long, Transaction> transactionsTable;

        // Transactions that have validated dependencies.
        private readonly ConcurrentQueue<Transaction> dependencyQueue;

        // Transactions that are waiting on group commit.
        private readonly ConcurrentQueue<Tuple<CommitRecord, Transaction>> groupCommitQueue;

        // Queue of committed transactions in commit order.
        private readonly ConcurrentQueue<Transaction> checkpointQueue;
        private readonly Queue<Transaction> checkpointRetryQueue = new Queue<Transaction>(MaxCheckpointBatchSize);

        private long checkpointedLSN;

        private readonly Timer gcTimer;

        protected readonly Logger Logger;

        protected TransactionManagerBase(TransactionLog transactionLog, TransactionsConfiguration config)
        {
            this.transactionLog = transactionLog;
            this.config = config;

            activeTransactionsTracker = new ActiveTransactionsTracker(config, this.transactionLog, LogManager.GetLogger);

            transactionsTable = new ConcurrentDictionary<long, Transaction>(2, 1000000);

            dependencyQueue = new ConcurrentQueue<Transaction>();
            groupCommitQueue = new ConcurrentQueue<Tuple<CommitRecord, Transaction>>();
            checkpointQueue = new ConcurrentQueue<Transaction>();

            checkpointedLSN = 0;

            gcTimer = new Timer(GC);

            this.Logger = LogManager.GetLogger("TransactionManager");
        }

        #region ITransactionManager

        public async Task StartAsync()
        {
            await transactionLog.Initialize();
            CommitRecord record = await transactionLog.GetFirstCommitRecord();
            long prevLSN = 0;
            while (record != null)
            {
                Transaction tx = new Transaction(record.TransactionId)
                {
                    State = TransactionState.Committed,
                    LSN = record.LSN,
                    Info = new TransactionInfo(record.TransactionId)
                };

                if (prevLSN == 0)
                {
                    checkpointedLSN = record.LSN - 1;
                }
                prevLSN = record.LSN;

                foreach (var resource in record.Resources)
                {
                    tx.Info.WriteSet.Add(resource, 1);
                }

                transactionsTable[record.TransactionId] = tx;
                checkpointQueue.Enqueue(tx);
                this.SignalCheckpointEnqueued();

                record = await transactionLog.GetNextCommitRecord();
            }

            await transactionLog.EndRecovery();
            var maxAllocatedTransactionId = await transactionLog.GetStartRecord();

            activeTransactionsTracker.Start(maxAllocatedTransactionId);

            this.BeginDependencyCompletionLoop();
            this.BeginGroupCommitLoop();
            this.BeginCheckpointLoop();

            gcTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));
        }

        public Task StopAsync()
        {
            this.Dispose(true);

            return Task.CompletedTask;
        }

        public long StartTransaction(TimeSpan timeout)
        {
            var transactionId = activeTransactionsTracker.GetNewTransactionId();

            Transaction tx = new Transaction(transactionId)
            {
                State = TransactionState.Started,
                ExpirationTime = DateTime.UtcNow.Ticks + timeout.Ticks,
            };

            transactionsTable[transactionId] = tx;

            return tx.TransactionId;
        }

        public void AbortTransaction(long transactionId, OrleansTransactionAbortedException reason)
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
                        var cascading = new OrleansCascadingAbortException(waiting.Info.TransactionId, tx.TransactionId);
                        AbortTransaction(waiting.Info.TransactionId, cascading);
                    }

                    tx.CompletionTime = DateTime.UtcNow.Ticks;
                    tx.AbortingException = reason;
                }
            }
        }

        public void CommitTransaction(TransactionInfo transactionInfo)
        {
            Transaction tx;
            if (transactionsTable.TryGetValue(transactionInfo.TransactionId, out tx))
            {
                bool abort = false;
                long cascadingDependentId = 0;

                bool pending = false;
                bool signal = false;
                lock (tx)
                {
                    if (tx.State == TransactionState.Started)
                    {
                        tx.Info = transactionInfo;

                        // Check our dependent transactions.
                        // - If all dependent transactions committed, put transaction in validating queue 
                        //   (dependencyQueue)
                        // - If at least one dependent transaction aborted, abort.
                        // - If at least one dependent transaction is still pending, put in pending queue
                        //   (dependentTx.WaitingTransactions)
                        foreach (var dependentId in tx.Info.DependentTransactions)
                        {
                            // Transaction does not exist in the transaction table; 
                            // therefore, presumed abort.
                            Transaction dependentTx;
                            if (!transactionsTable.TryGetValue(dependentId, out dependentTx))
                            {
                                abort = true;
                                cascadingDependentId = dependentId;
                                break;
                            }

                            // NOTE: our deadlock prevention mechanism ensures that we are acquiring
                            // the locks in proper order and there is no risk of deadlock.
                            lock (dependentTx)
                            {
                                // Dependent transactions has aborted; therefore, abort.
                                if (dependentTx.State == TransactionState.Aborted)
                                {
                                    abort = true;
                                    cascadingDependentId = dependentId;
                                    break;
                                }

                                // Dependent transaction is still executing or has a pending dependency.
                                if (dependentTx.State == TransactionState.Started ||
                                    dependentTx.State == TransactionState.PendingDependency)
                                {
                                    pending = true;
                                    dependentTx.WaitingTransactions.Add(tx);
                                    tx.PendingCount++;
                                }
                            }
                        }

                        if (abort)
                        {
                            AbortTransaction(transactionInfo.TransactionId, new OrleansCascadingAbortException(transactionInfo.TransactionId, cascadingDependentId));
                        }
                        else if (pending)
                        {
                            tx.State = TransactionState.PendingDependency;
                        }
                        else
                        {
                            tx.State = TransactionState.Validated;
                            dependencyQueue.Enqueue(tx);
                            signal = true;
                        }
                    }

                }
                if (signal)
                {
                    this.SignalDependencyEnqueued();
                }
            }
            else
            {
                // Don't have a record of the transaction any more so presumably it's aborted.
                throw new OrleansTransactionAbortedException(transactionInfo.TransactionId, "Transaction presumed to be aborted");
            }
        }

        public TransactionStatus GetTransactionStatus(long transactionId, out OrleansTransactionAbortedException abortingException)
        {
            abortingException = null;
            Transaction tx;
            if (transactionsTable.TryGetValue(transactionId, out tx))
            {
                if (tx.State == TransactionState.Aborted)
                {
                    lock (tx)
                    {
                        abortingException = tx.AbortingException;
                    }
                    return TransactionStatus.Aborted;
                }
                else if (tx.State == TransactionState.Committed || tx.State == TransactionState.Checkpointed)
                {
                    return TransactionStatus.Committed;
                }
                else
                {
                    return TransactionStatus.InProgress;
                }
            }
            return TransactionStatus.Unknown;
        }

        public long GetReadOnlyTransactionId()
        {
            long readId = activeTransactionsTracker.GetSmallestActiveTransactionId();
            if (readId > 0)
            {
                readId--;
            }
            return readId;
        }

        #endregion

        protected abstract void BeginDependencyCompletionLoop();
        protected abstract void BeginGroupCommitLoop();
        protected abstract void BeginCheckpointLoop();
        protected abstract void SignalDependencyEnqueued();
        protected abstract void SignalGroupCommitEnqueued();
        protected abstract void SignalCheckpointEnqueued();

        protected bool CheckDependenciesCompleted()
        {
            bool processed = false;
            Transaction tx;
            while (dependencyQueue.TryDequeue(out tx))
            {
                processed = true;
                CommitRecord commitRecord = new CommitRecord();

                commitRecord.TransactionId = tx.TransactionId;

                foreach (var resource in tx.Info.WriteSet.Keys)
                {
                    commitRecord.Resources.Add(resource);
                }
                groupCommitQueue.Enqueue(new Tuple<CommitRecord, Transaction>(commitRecord, tx));
                this.SignalGroupCommitEnqueued();

                // We don't need to hold the transaction lock any more to access
                // the WaitingTransactions set, since nothing can be added to it
                // after this point.

                // If a transaction is waiting on us, decrement their waiting count;
                //  - if they are no longer waiting, mark as validated.
                // TODO: Can't we clear WaitingTransactions here and no longer track it?
                foreach (var waiting in tx.WaitingTransactions)
                {
                    bool signal = false;
                    lock (waiting)
                    {
                        if (waiting.State != TransactionState.Aborted)
                        {
                            waiting.PendingCount--;

                            if (waiting.PendingCount == 0)
                            {
                                waiting.State = TransactionState.Validated;
                                dependencyQueue.Enqueue(waiting);
                                signal = true;
                            }
                        }
                    }
                    if (signal)
                    {
                        this.SignalDependencyEnqueued();
                    }
                }
            }

            return processed;
        }

        protected async Task<bool> GroupCommit()
        {
            bool processed = false;
            int batchSize = groupCommitQueue.Count;
            List<CommitRecord> records = new List<CommitRecord>(batchSize);
            List<Transaction> transactions = new List<Transaction>(batchSize);
            while (batchSize > 0)
            {
                processed = true;
                Tuple<CommitRecord, Transaction> t;
                if (groupCommitQueue.TryDequeue(out t))
                {
                    records.Add(t.Item1);
                    transactions.Add(t.Item2);
                    batchSize--;
                }
                else
                {
                    break;
                }
                
            }

            try
            {
                await transactionLog.Append(records);
            }
            catch (Exception e)
            {
                this.Logger.Error(0, "Group Commit error", e);
                // Failure to get an acknowledgment of the commits from the log (e.g. timeout exception)
                // will put the transactions in doubt. We crash and let this be handled in recovery.
                // TODO: handle other exceptions more gracefuly
                throw;

            }

            for (int i = 0; i < transactions.Count; i++)
            {
                var transaction = transactions[i];
                lock (transaction)
                {
                    transaction.State = TransactionState.Committed;
                    transaction.LSN = records[i].LSN;
                    transaction.CompletionTime = DateTime.UtcNow.Ticks;
                }
                checkpointQueue.Enqueue(transaction);
                this.SignalCheckpointEnqueued();
            }

            return processed;
        }

        internal async Task<bool> Checkpoint(Dictionary<ITransactionalResource, long> resources, List<Transaction> transactions)
        {
            // Rather than continue processing forever, only process the number of transactions which were waiting at invocation time.
            var total = this.checkpointRetryQueue.Count + checkpointQueue.Count;

            // The maximum number of transactions checkpointed in each batch.
            int batchSize = Math.Min(total, MaxCheckpointBatchSize);
            long lsn = 0;
            
            try
            {
                var processed = 0;
                while (processed < total && (this.checkpointRetryQueue.Count > 0 || !checkpointQueue.IsEmpty))
                {
                    resources.Clear();
                    transactions.Clear();

                    // Take a batch of transactions to checkpoint.
                    var currentBatchSize = 0;
                    while (currentBatchSize < batchSize)
                    {
                        currentBatchSize++;
                        Transaction tx;

                        // If some previous operation had failed, retry it before proceeding with new work.
                        if (this.checkpointRetryQueue.Count > 0) tx = this.checkpointRetryQueue.Dequeue();
                        else if (!checkpointQueue.TryDequeue(out tx)) break;

                        foreach (var resource in tx.Info.WriteSet.Keys)
                        {
                            resources[resource] = tx.Info.TransactionId;
                        }

                        lsn = Math.Max(lsn, tx.LSN);
                        transactions.Add(tx);
                    }

                    processed += currentBatchSize;

                    // If the transaction involved writes, send a commit notification to each resource which performed
                    // a write and wait for acknowledgement.
                    if (resources.Count > 0)
                    {
                        // Send commit notifications to all of the resources involved.
                        var completion = new MultiTaskCompletionSource(resources.Count);
                        foreach (var resource in resources)
                        {
                            NotifyResourceOfCommit(resource.Key, resource.Value, completion);
                        }

                        // Wait for the commit notifications to be acknowledged by the resources.
                        await completion.Task;
                    }

                    // Mark the transactions as checkpointed.
                    foreach (var tx in transactions)
                    {
                        lock (tx)
                        {
                            tx.State = TransactionState.Checkpointed;
                            tx.HighestActiveTransactionIdAtCheckpoint = activeTransactionsTracker.GetHighestActiveTransactionId();
                        }
                    }

                    // Allow the transaction log to be truncated.
                    this.checkpointedLSN = lsn;
                }
            }
            catch (Exception e)
            {
                // Retry all failed checkpoint operations.
                foreach (var tx in transactions) this.checkpointRetryQueue.Enqueue(tx);

                this.Logger.Error(0, "Failure during checkpoint", e);
                throw;
            }

            return total > 0;
        }

        private static void NotifyResourceOfCommit(ITransactionalResource resource, long transaction, MultiTaskCompletionSource completionSource)
        {
            resource.Commit(transaction)
                    .ContinueWith(
                        (result, state) =>
                        {
                            var completion = (MultiTaskCompletionSource)state;
                            if (result.Exception != null) completion.SetException(result.Exception);
                            else completion.SetOneResult();
                        },
                        completionSource,
                        CancellationToken.None,
                        TaskContinuationOptions.ExecuteSynchronously,
                        TaskScheduler.Default);
        }

        private void GC(object args)
        {
            //
            // Truncate log
            //
            if (checkpointedLSN > 0)
            {
                try
                {
                    transactionLog.TruncateLog(checkpointedLSN - 1).Wait();
                }
                catch (Exception e)
                {
                    this.Logger.Error(0, $"Failed to truncate log. LSN: {checkpointedLSN}", e);
                }
            }

            //
            // Timeout expired transactions
            //
            long now = DateTime.UtcNow.Ticks;
            foreach (var txRecord in transactionsTable)
            {
                if (txRecord.Value.State == TransactionState.Started &&
                    txRecord.Value.ExpirationTime < now)
                {
                    AbortTransaction(txRecord.Key, new OrleansTransactionTimeoutException(txRecord.Key));
                }
            }

            //
            // Find the oldest active transaction
            //
            long lowestActiveId = activeTransactionsTracker.GetSmallestActiveTransactionId();
            long highestActiveId = activeTransactionsTracker.GetHighestActiveTransactionId();
            while (lowestActiveId <= highestActiveId)
            {
                Transaction tx = null;

                if (transactionsTable.TryGetValue(lowestActiveId, out tx))
                {
                    if (tx.State != TransactionState.Aborted &&
                        tx.State != TransactionState.Checkpointed)
                    {
                        break;
                    }
                }

                lowestActiveId++;
                activeTransactionsTracker.PopSmallestActiveTransactionId();
            }

            //
            // Remove transactions that we no longer need to keep a record of from transactions table.
            // a transaction is presumed to be aborted if we try to look it up and it does not exist in the
            // table.
            //
            foreach (var txRecord in transactionsTable)
            {
                if (txRecord.Value.State == TransactionState.Aborted &&
                    txRecord.Value.CompletionTime + this.config.TransactionRecordPreservationDuration.Ticks < DateTime.UtcNow.Ticks)
                {
                    Transaction temp;
                    transactionsTable.TryRemove(txRecord.Key, out temp);
                }
                else if (txRecord.Value.State == TransactionState.Checkpointed)
                {
                    lock (txRecord.Value)
                    {
                        if (txRecord.Value.HighestActiveTransactionIdAtCheckpoint < activeTransactionsTracker.GetSmallestActiveTransactionId() &&
                            txRecord.Value.CompletionTime + this.config.TransactionRecordPreservationDuration.Ticks < DateTime.UtcNow.Ticks)
                        {
                            // The oldest active transaction started after this transaction was checkpointed
                            // so no in progress transaction is going to take a dependency on this transaction
                            // which means we can safely forget about it.

                            // When receiving an arbitrarily delayed message, a transaction that may have committed
                            // will appear to have aborted, causing the delayed transaction to abort.
                            Transaction temp;
                            transactionsTable.TryRemove(txRecord.Key, out temp);
                        }
                    }
                }
            }

            //
            // Schedule next GC cycle
            //
            gcTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));
        }

        public void Dispose()
        {
            this.Dispose(true);
            System.GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.activeTransactionsTracker.Dispose();
                this.gcTimer.Dispose();
            }
        }
    }
}
