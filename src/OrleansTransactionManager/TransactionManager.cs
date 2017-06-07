using System;
using System.Collections.Generic;
using System.Threading;
using Orleans.Runtime;

namespace Orleans.Transactions
{
    public class TransactionManager : TransactionManagerBase
    {
        private const int ThreadEventTimeoutMilliseconds = 5000;

        private readonly Thread dependencyThread;
        private readonly AutoResetEvent dependencyEvent;

        private readonly Thread commitThread;
        private readonly AutoResetEvent commitEvent;

        private readonly Thread checkpointThread;
        private readonly AutoResetEvent checkpointEvent;

        private bool isRunning;

        public TransactionManager(TransactionLog transactionLog, TransactionsConfiguration config)
            : base(transactionLog, config)
        {
            dependencyEvent = new AutoResetEvent(false);
            commitEvent = new AutoResetEvent(false);
            checkpointEvent = new AutoResetEvent(false);

            dependencyThread = new Thread(DependencyCompletionLoop);
            commitThread = new Thread(GroupCommitLoop);
            checkpointThread = new Thread(CheckpointLoop);

            isRunning = true;
        }

        protected override void BeginDependencyCompletionLoop()
        {
            dependencyThread.Start();
        }

        protected override void BeginGroupCommitLoop()
        {
            commitThread.Start();
        }

        protected override void BeginCheckpointLoop()
        {
            checkpointThread.Start();
        }

        protected override void SignalDependencyEnqueued()
        {
            dependencyEvent.Set();
        }

        protected override void SignalGroupCommitEnqueued()
        {
            commitEvent.Set();
        }

        protected override void SignalCheckpointEnqueued()
        {
            checkpointEvent.Set();
        }

        protected override void Dispose(bool disposing)
        {
            isRunning = false;

            base.Dispose(disposing);

            if (disposing)
            {
                dependencyEvent?.Close();
                commitEvent?.Close();
                checkpointEvent?.Close();

                dependencyThread?.Join();
                commitThread?.Join();
                checkpointThread?.Join();
            }
        }

        private void DependencyCompletionLoop()
        {
            while (isRunning)
            {
                try
                {
                    if (dependencyEvent.WaitOne(ThreadEventTimeoutMilliseconds))
                    {
                        base.CheckDependenciesCompleted();
                    }
                }
                catch (Exception exception)
                {
                    this.Logger.Warn(ErrorCode.Transactions_TMError, "Ignoring exception in " + nameof(this.DependencyCompletionLoop), exception);
                }
            }
        }

        private void GroupCommitLoop()
        {
            while (isRunning)
            {
                try
                {
                    if (commitEvent.WaitOne(ThreadEventTimeoutMilliseconds))
                    {
                        base.GroupCommit().GetAwaiter().GetResult();
                    }
                }
                catch (Exception exception)
                {
                    this.Logger.Warn(ErrorCode.Transactions_TMError, "Ignoring exception in " + nameof(this.GroupCommitLoop), exception);
                }
            }
        }

        private void CheckpointLoop()
        {
            Dictionary<ITransactionalResource, TransactionId> resources = new Dictionary<ITransactionalResource, TransactionId>();
            List<Transaction> transactions = new List<Transaction>();
            while (isRunning)
            {
                try
                {
                    // Maybe impose a max per batch to decrease latency?
                    if (checkpointEvent.WaitOne(ThreadEventTimeoutMilliseconds))
                    {
                        base.Checkpoint(resources, transactions).Wait();
                    }
                }
                catch (Exception exception)
                {
                    this.Logger.Warn(ErrorCode.Transactions_TMError, "Ignoring exception in " + nameof(this.CheckpointLoop), exception);
                }
            }
        }
    }
}
