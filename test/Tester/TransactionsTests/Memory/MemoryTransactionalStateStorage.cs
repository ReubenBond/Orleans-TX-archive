using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Storage;

namespace Tester.TransactionsTests.Memory
{
    public class MemoryTransactionalStateStorage<S> : ITransactionalStateStorage<S>
        where S : class, new()
    {
        private S state = new S();
        private SortedDictionary<long, PendingTransactionState<S>> pending = new SortedDictionary<long, PendingTransactionState<S>>();
        private string metaData;
        private string eTag = Guid.NewGuid().ToString();

        public async Task<TransactionalStorageLoadResponse<S>> Load(string stateName)
        {
            await Task.Delay(20);

            return new TransactionalStorageLoadResponse<S>()
            {
                ETag = eTag,
                Metadata = metaData,  // is null on first load
                CommittedState = state,
                PendingStates = pending.Values.ToList()
            };
        }

        public async Task<string> Store(string stateName, string expectedETag, string metadata, List<PendingTransactionState<S>> statesToPrepare, long? commitUpTo, long? abortAfter)
        {
            await Task.Delay(20);

            if (expectedETag != eTag)
                throw new InconsistentStateException();

            this.metaData = metadata;

            foreach (var s in statesToPrepare)
            {
                pending[s.SequenceId] = s;
            }

            if (commitUpTo.HasValue)
            {
                state = pending[commitUpTo.Value].State;

                while(pending.FirstOrDefault().Value?.SequenceId < commitUpTo.Value)
                {
                    pending.Remove(pending.ElementAt(0).Value.SequenceId);
                }
            }

            if (abortAfter.HasValue)
            {
                while (pending.LastOrDefault().Value?.SequenceId > abortAfter.Value)
                {
                    pending.Remove(pending.ElementAt(pending.Count - 1).Value.SequenceId);
                }
            }
            
            eTag = Guid.NewGuid().ToString();
            return eTag;
        }
    }
}
