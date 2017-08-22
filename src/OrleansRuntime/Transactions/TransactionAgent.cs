

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Orleans.Runtime;
using Orleans.Concurrency;
using System.Threading;

namespace Orleans.Transactions
{
    [Reentrant]
    internal class TransactionAgent : SystemTarget, ITransactionAgent, ITransactionAgentSystemTarget /*, ISiloShutdownParticipant*/
    {
        private readonly ITransactionServiceFactory serviceFactory;

        private ITransactionStartService tmStartProxy;
        private volatile ITransactionCommitService tmCommitProxy;

        //private long abortSequenceNumber;
        private long abortLowerBound;
        private readonly ConcurrentDictionary<long, long> abortedTransactions;

        private readonly ConcurrentQueue<Tuple<TimeSpan, TaskCompletionSource<long>>> transactionStartQueue;
        private readonly ConcurrentQueue<TransactionInfo> transactionCommitQueue;
        private readonly ConcurrentDictionary<long, TaskCompletionSource<bool>> commitCompletions;
        private readonly HashSet<long> outstandingCommits;

        private readonly Logger logger;
        private Stopwatch stopwatch = new Stopwatch();
         
        private IGrainTimer requestProcessor;
        private Task startTransactionsTask = TaskDone.Done;
        private Task commitTransactionsTask = TaskDone.Done;


        public long ReadOnlyTransactionId { get; private set; }

        public TransactionAgent(ILocalSiloDetails siloDetails, ITransactionServiceFactory serviceFactory)
            : base(Constants.TransactionAgentSystemTargetId, siloDetails.SiloAddress)
        {
            logger = LogManager.GetLogger("TransactionAgent");
            this.serviceFactory = serviceFactory;
            tmStartProxy = null;
            tmCommitProxy = null;
            ReadOnlyTransactionId = 0;
            //abortSequenceNumber = 0;
            abortLowerBound = 0;


            abortedTransactions = new ConcurrentDictionary<long, long>();
            transactionStartQueue = new ConcurrentQueue<Tuple<TimeSpan, TaskCompletionSource<long>>>();
            transactionCommitQueue = new ConcurrentQueue<TransactionInfo>();
            commitCompletions = new ConcurrentDictionary<long, TaskCompletionSource<bool>>();
            outstandingCommits = new HashSet<long>();

            stopwatch.Start();
        }

        #region ITransactionAgent

        public async Task<ITransactionInfo> StartTransaction(bool readOnly, TimeSpan timeout)
        {
            if (readOnly)
            {
                return new TransactionInfo(ReadOnlyTransactionId, true);
            }

            string starttime = null;
            if (logger.IsVerbose)
            {
                starttime = stopwatch.Elapsed.TotalMilliseconds.ToString("f2");
            }


            TransactionsStatisticsGroup.OnTransactionStartRequest();
            var completion = new TaskCompletionSource<long>();
            transactionStartQueue.Enqueue(new Tuple<TimeSpan, TaskCompletionSource<long>>(timeout, completion));

            long id = await completion.Task;

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"A1 {id} Starting    {starttime}");
                logger.Verbose2($"A2 {id} Executing   {stopwatch.Elapsed.TotalMilliseconds:f2}");
            }

            return new TransactionInfo(id);
        }

        public async Task Commit(ITransactionInfo info)
        {
            var transactionInfo = (TransactionInfo)info;

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"A3 {info.Id} Preparing   {stopwatch.Elapsed.TotalMilliseconds:f2}");
            }

            TransactionsStatisticsGroup.OnTransactionCommitRequest();

            if (transactionInfo.IsReadOnly)
            {
                return;
            }

            var completion = new TaskCompletionSource<bool>();
            bool canCommit = true;

            List<Task<bool>> prepareTasks = new List<Task<bool>>(transactionInfo.WriteSet.Count);
            foreach (var g in transactionInfo.WriteSet.Keys)
            {
                TransactionalResourceVersion write = TransactionalResourceVersion.Create(transactionInfo.TransactionId, transactionInfo.WriteSet[g]);
                TransactionalResourceVersion? read = null;
                if (transactionInfo.ReadSet.ContainsKey(g))
                {
                    read = transactionInfo.ReadSet[g];
                    transactionInfo.ReadSet.Remove(g);
                }
                prepareTasks.Add(g.Prepare(transactionInfo.TransactionId, write, read));
            }

            foreach (var g in transactionInfo.ReadSet.Keys)
            {
                TransactionalResourceVersion read = transactionInfo.ReadSet[g];
                prepareTasks.Add(g.Prepare(transactionInfo.TransactionId, null, read));
            }

            await Task.WhenAll(prepareTasks);
            foreach (var t in prepareTasks)
            {
                if (!t.Result)
                {
                    canCommit = false;
                }
            }

            if (!canCommit)
            {
                TransactionsStatisticsGroup.OnTransactionAborted();
                abortedTransactions.TryAdd(transactionInfo.TransactionId, 0);
                throw new OrleansPrepareFailedException(transactionInfo.TransactionId.ToString());
            }

            if (logger.IsVerbose)
            {
                logger.Verbose2($"A4 {info.Id} Committing  {stopwatch.Elapsed.TotalMilliseconds:f2}");
            }

            commitCompletions.TryAdd(transactionInfo.TransactionId, completion);
            transactionCommitQueue.Enqueue(transactionInfo);
            await completion.Task;

            if (logger.IsVerbose)
            {
                logger.Verbose2($"A5 {info.Id} Finished    {stopwatch.Elapsed.TotalMilliseconds:f2}");
            }
        }

        public void Abort(ITransactionInfo info, OrleansTransactionAbortedException reason)
        {
            var transactionInfo = (TransactionInfo)info;

            abortedTransactions.TryAdd(transactionInfo.TransactionId, 0);
            foreach (var g in transactionInfo.WriteSet.Keys)
            {
                g.Abort(transactionInfo.TransactionId).Ignore();
            }

            // TODO: should we wait for the abort tasks to complete before returning?
            // If so, how do we handle exceptions?

            // There is no guarantee that the WriteSet is complete and has all the grains.
            // Notify the TM of the abort as well.
            var proxy = this.tmCommitProxy;
            if (proxy != null)
            {
                proxy.AbortTransaction(transactionInfo.TransactionId, reason).Ignore();
            }
        }

        public bool IsAborted(long transactionId)
        {
            if (transactionId <= abortLowerBound)
            {
                return true;
            }

            return abortedTransactions.ContainsKey(transactionId) || transactionId < this.abortLowerBound;
        }

        #endregion


        private async Task ProcessRequests(object args)
        {
            // NOTE: This code is a bit complicated because we want to issue both start and commit requests,
            // but wait for each one separately in its own continuation. This can be significantly simplified
            // if we can register a separate timer for start and commit.

            List<TransactionInfo> committingTransactions = new List<TransactionInfo>();
            List<TimeSpan> startingTransactions = new List<TimeSpan>();
            List<TaskCompletionSource<long>> startCompletions = new List<TaskCompletionSource<long>>();


            while (transactionCommitQueue.Count > 0 || transactionStartQueue.Count > 0 || outstandingCommits.Count > 0)
            {
                var initialAbortLowerBound = this.abortLowerBound;

                await Task.Yield();
                await WaitForWork();
                
                int startCount = transactionStartQueue.Count;
                while (startCount > 0 && startTransactionsTask.IsCompleted)
                {
                    Tuple<TimeSpan, TaskCompletionSource<long>> elem;
                    transactionStartQueue.TryDequeue(out elem);
                    startingTransactions.Add(elem.Item1);
                    startCompletions.Add(elem.Item2);

                    startCount--;
                }

                int commitCount = transactionCommitQueue.Count;
                while (commitCount > 0 && commitTransactionsTask.IsCompleted)
                {
                    TransactionInfo elem;
                    transactionCommitQueue.TryDequeue(out elem);
                    committingTransactions.Add(elem);
                    outstandingCommits.Add(elem.TransactionId);

                    commitCount--;
                }


                if (startingTransactions.Count > 0 && startTransactionsTask.IsCompleted)
                {
                    if (logger.IsVerbose)
                    {
                        logger.Verbose(ErrorCode.Transactions_SendingTMRequest, $"Calling TM to start {startingTransactions.Count} transactions");
                    }

                    var startProxy = tmStartProxy ?? (tmStartProxy = await this.serviceFactory.GetTransactionStartService());
                    startTransactionsTask = startProxy.StartTransactions(startingTransactions).ContinueWith(
                        async startRequest =>
                        {
                            try
                            {
                                var startResponse = await startRequest;
                                var startedIds = startResponse.TransactionId;

                                // reply to clients with results
                                for (int i = 0; i < startCompletions.Count; i++)
                                {
                                    TransactionsStatisticsGroup.OnTransactionStarted();
                                    startCompletions[i].SetResult(startedIds[i]);
                                }

                                // Refresh cached values using new values from TM.
                                this.ReadOnlyTransactionId = Math.Max(this.ReadOnlyTransactionId, startResponse.ReadOnlyTransactionId);
                                this.abortLowerBound = Math.Max(this.abortLowerBound, startResponse.AbortLowerBound);

                                if (logger.IsVerbose)
                                {
                                    logger.Verbose(ErrorCode.Transactions_ReceivedTMResponse, $"{startingTransactions.Count} transactions started. readOnlyTransactionId {ReadOnlyTransactionId}, abortLowerBound {abortLowerBound}");
                                }
                            }
                            catch (Exception e)
                            {
                                logger.Error(ErrorCode.Transactions_TMError, "", e);

                                foreach (var completion in startCompletions)
                                {
                                    TransactionsStatisticsGroup.OnTransactionStartFailed();
                                    completion.SetException(new OrleansStartTransactionFailedException(e));
                                }

                                tmStartProxy = null; // Force refreshing the reference.
                            }

                            startingTransactions.Clear();
                            startCompletions.Clear();
                        });
                }

                if ((committingTransactions.Count > 0 || outstandingCommits.Count > 0) && commitTransactionsTask.IsCompleted)
                {
                    if (logger.IsVerbose)
                    {
                       logger.Verbose(ErrorCode.Transactions_SendingTMRequest, $"Calling TM to commit {committingTransactions.Count} transactions");
                    }

                    var commitProxy = tmCommitProxy ?? (tmCommitProxy = await this.serviceFactory.GetTransactionCommitService());
                    commitTransactionsTask = commitProxy.CommitTransactions(committingTransactions, outstandingCommits).ContinueWith(
                        async commitRequest =>
                        {
                            try
                            {
                                var commitResponse = await commitRequest;
                                var commitResults = commitResponse.CommitResult;

                                // reply to clients with the outcomes we received from the TM.
                                foreach (var completedId in commitResults.Keys)
                                {
                                    outstandingCommits.Remove(completedId);

                                    TaskCompletionSource<bool> completion;
                                    if (commitCompletions.TryRemove(completedId, out completion))
                                    {
                                        if (commitResults[completedId].Success)
                                        {
                                            TransactionsStatisticsGroup.OnTransactionCommitted();
                                            completion.SetResult(true);
                                        }
                                        else
                                        {
                                            if (commitResults[completedId].AbortingException != null)
                                            {
                                                TransactionsStatisticsGroup.OnTransactionAborted();
                                                completion.SetException(commitResults[completedId].AbortingException);
                                            }
                                            else
                                            {
                                                TransactionsStatisticsGroup.OnTransactionInDoubt();
                                                completion.SetException(new OrleansTransactionInDoubtException(completedId.ToString()));
                                            }
                                        }
                                    }
                                }

                                // Refresh cached values using new values from TM.
                                this.ReadOnlyTransactionId = Math.Max(this.ReadOnlyTransactionId, commitResponse.ReadOnlyTransactionId);
                                this.abortLowerBound = Math.Max(this.abortLowerBound, commitResponse.AbortLowerBound);

                                if (logger.IsVerbose)
                                {
                                    logger.Verbose(ErrorCode.Transactions_ReceivedTMResponse, $"{committingTransactions.Count} transactions committed. readOnlyTransactionId {ReadOnlyTransactionId}, abortLowerBound {abortLowerBound}");
                                }
                            }
                            catch (Exception e)
                            {
                                logger.Error(ErrorCode.Transactions_TMError, "", e);

                                // Propagate the exception to every transaction in the request.
                                foreach (var tx in committingTransactions)
                                {
                                    TransactionsStatisticsGroup.OnTransactionInDoubt();

                                    TaskCompletionSource<bool> completion;
                                    if (commitCompletions.TryRemove(tx.TransactionId, out completion))
                                    {
                                        outstandingCommits.Remove(tx.TransactionId);
                                        completion.SetException(new OrleansTransactionInDoubtException(tx.TransactionId.ToString()));
                                    }
                                }

                                tmCommitProxy = null; // Force refreshing the reference.
                            }

                            committingTransactions.Clear();
                        });

                    // Removed transactions below the abort lower bound.
                    if (this.abortLowerBound != initialAbortLowerBound)
                    {
                        foreach (var aborted in this.abortedTransactions)
                        {
                            if (aborted.Key < this.abortLowerBound)
                            {
                                long ignored;
                                this.abortedTransactions.TryRemove(aborted.Key, out ignored);
                            }
                        }
                    }
                }
            }

        }

        private Task WaitForWork()
        {
            // Returns a task that can be waited on until the RequestProcessor has
            // actionable work. The purpose is to avoid looping indefinitely while waiting
            // for the outstanding start or commit requests to complete.
            List<Task> toWait = new List<Task>();

            if (transactionStartQueue.Count > 0)
            {
                toWait.Add(startTransactionsTask);
            }

            if (transactionCommitQueue.Count > 0)
            {
                toWait.Add(commitTransactionsTask);
            }

            if (toWait.Count == 0)
            {
                return TaskDone.Done;
            }

            return Task.WhenAny(toWait);
        }

        public Task Start()
        {
            requestProcessor = GrainTimer.FromTaskCallback(this.RuntimeClient.Scheduler, ProcessRequests, null, TimeSpan.FromMilliseconds(0), TimeSpan.FromMilliseconds(10), "TransactionAgent");
            requestProcessor.Start();
            return TaskDone.Done;
        }

    }
}
