using Orleans.Runtime;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    internal class TransactionAgentTest : SystemTarget, ITransactionAgent, ITransactionAgentSystemTarget /*, ISiloShutdownParticipant*/
    {

        public TransactionId ReadOnlyTransactionId { get; private set; }

        public TransactionAgentTest(GrainId grain, SiloAddress currentSilo) : base(grain, currentSilo) { }

        public Task Start()
        {
            ReadOnlyTransactionId = new TransactionId(0);
            return TaskDone.Done;
        }

        public Task<TransactionInfo> StartTransaction(bool readOnly, TimeSpan timeout)
        {
            TransactionId id;

            lock (currentTransactionId)
            {
                // Create a copy of the current executing transaction identifier and increment for the next transaction.
                id = currentTransactionId.Clone().increment();
            }
            var info = new TransactionInfo(id, readOnly);
            return Task.FromResult<TransactionInfo>(info);
        }

        public async Task Commit(TransactionInfo transactionInfo)
        {
            bool canCommit = true;
            int index = 0;
            Task<bool>[] prepareTasks = new Task<bool>[transactionInfo.WriteSet.Count];
            foreach (var g in transactionInfo.WriteSet.Keys)
            {
                TransactionalResourceVersion write = TransactionalResourceVersion.Create(transactionInfo.TransactionId, transactionInfo.WriteSet[g]);
                prepareTasks[index++] = g.Prepare(transactionInfo.TransactionId, write, null);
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
                abortedTransactions.TryAdd(transactionInfo.TransactionId, 0);
                throw new OrleansPrepareFailedException(transactionInfo.TransactionId);
            }
        }

        public void Abort(TransactionInfo transactionInfo, OrleansTransactionAbortedException reason)
        {
            abortedTransactions.TryAdd(transactionInfo.TransactionId, 0);
        }

        public bool IsAborted(TransactionId transactionId)
        {
            return abortedTransactions.ContainsKey(transactionId);
        }


        private TransactionId currentTransactionId = new TransactionId(0);
        private ConcurrentDictionary<TransactionId, long> abortedTransactions = new ConcurrentDictionary<TransactionId, long>();

    }
}
