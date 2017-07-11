using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace Tester.TransactionsTests.Memory
{
    public class MemoryCustomTransactionalStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
        private readonly S state = new S();
        private readonly Dictionary<string, E> prepared = new Dictionary<string, E>();
        private string metaData;
        private string eTag = Guid.NewGuid().ToString();
        private Action<S, E> applicationFunction;

        public Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            this.applicationFunction = applicationFunction;
            return Task.CompletedTask;
        }

        public Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            return Task.FromResult(new TransactionalStorageLoadResponse<S, E>()
            {
                ETag = eTag,
                JsonMetaData = metaData,  // is null on first load
                StableState = state,
                PreparedEvents = prepared
            });

        }

        public Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, E> prepare, List<string> confirm, HashSet<string> cancel)
        {

            if (expectedETag != eTag)
                throw new EtagViolationException();

            metaData = jsonMetaData;

            foreach (var kvp in prepare)
            {
                prepared.Add(kvp.Key, kvp.Value);
            }

            foreach (var c in cancel)
            {
                prepared.Remove(c);
            }

            foreach (var c in confirm)
            {
                this.applicationFunction(state, prepared[c]);
                prepared.Remove(c);
            }

            eTag = Guid.NewGuid().ToString();
            return Task.FromResult(eTag);
        }
    }
}
