using Orleans.Runtime;
using System;
using System.Threading;

namespace Orleans.Transactions
{
    internal class ActiveTransactionsTracker : IDisposable
    {
        private readonly TransactionsConfiguration config;
        private readonly TransactionLog transactionLog;
        private readonly Logger logger;
        private readonly object lockObj;
        private readonly Thread allocationThread;
        private readonly AutoResetEvent allocationEvent;

        private TransactionId smallestActiveTransactionId;
        private TransactionId highestActiveTransactionId;

        private TransactionId maxAllocatedTransactionId;
        private volatile bool disposed;

        public ActiveTransactionsTracker(TransactionsConfiguration config, TransactionLog transactionLog, Factory<string, Logger> logFactory)
        {
            this.config = config;
            this.transactionLog = transactionLog;
            this.logger = logFactory(nameof(ActiveTransactionsTracker));
            lockObj = new object();

            allocationEvent = new AutoResetEvent(true);
            allocationThread = new Thread(AllocateTransactionId);
        }

        public void Start(TransactionId initialTransactionId)
        {
            smallestActiveTransactionId = initialTransactionId + 1;
            highestActiveTransactionId = initialTransactionId;
            maxAllocatedTransactionId = initialTransactionId;

            allocationThread.Start();
        }

        public TransactionId GetNewTransactionId()
        {
            TransactionId id;

            lock (highestActiveTransactionId)
            {
                id = highestActiveTransactionId.increment();
            }

            if (maxAllocatedTransactionId - highestActiveTransactionId <= config.AvailableTransactionIdThreshold)
            {
                // Signal the allocation thread to allocate more Ids
                allocationEvent.Set();
            }

            while (id > maxAllocatedTransactionId)
            {
                // Wait until the allocation thread catches up before returning.
                // This should never happen if we are pre-allocating fast enough.
                allocationEvent.Set();
                lock (lockObj)
                {
                }
            }

            return id;
        }

        public TransactionId GetSmallestActiveTransactionId()
        {
            // NOTE: this result is not strictly correct if there are NO active transactions
            // but for all purposes in which this is used it is still valid.
            // TODO: consider renaming this or handling the no active transactions case.
            lock(smallestActiveTransactionId)
            {
                return smallestActiveTransactionId;
            }
        }

        public TransactionId GetHighestActiveTransactionId()
        {
            // NOTE: this result is not strictly correct if there are NO active transactions
            // but for all purposes in which this is used it is still valid.
            // TODO: consider renaming this or handling the no active transactions case.
            lock (lockObj)
            {
                return TransactionId.Min(highestActiveTransactionId, maxAllocatedTransactionId);
            }
        }

        public void PopSmallestActiveTransactionId()
        {
            lock(smallestActiveTransactionId)
            {
                smallestActiveTransactionId.increment();
            }
        }

        private void AllocateTransactionId(object args)
        {
            while (!this.disposed)
            {
                try
                {
                    allocationEvent.WaitOne();
                    if (this.disposed) return;

                    lock (lockObj)
                    {
                        if (maxAllocatedTransactionId - highestActiveTransactionId <= config.AvailableTransactionIdThreshold)
                        {
                            var batchSize = config.TransactionIdAllocationBatchSize;
                            transactionLog.UpdateStartRecord(maxAllocatedTransactionId + batchSize).GetAwaiter().GetResult();

                            maxAllocatedTransactionId += batchSize;
                        }
                    }
                }
#if !NETSTANDARD
                catch (ThreadAbortException)
                {
                    throw;
                }
#endif
                catch (Exception exception)
                {
                    this.logger.Warn(
                        ErrorCode.Transactions_IdAllocationFailed,
                        "Ignoring exception in " + nameof(this.AllocateTransactionId),
                        exception);
                }
            }
        }

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.disposed = true;
                this.allocationEvent.Set();
                this.allocationEvent.Dispose();
            }
        }
    }
}
