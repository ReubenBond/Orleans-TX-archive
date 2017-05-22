using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnitTests.GrainInterfaces;
using Orleans.EventSourcing.Transactions;

namespace UnitTests.Grains.Transactions
{
    class CustomTransactionalStorageGrain<S, E> : Grain, ICustomTransactionalStorageGrain<S, E>
        where S : class, new()
        where E : class
    {
        // grain state represents storage
        private S state = new S();
        private Dictionary<string, E> prepared = new Dictionary<string, E>();
        private string metaData;
        private string eTag = Guid.NewGuid().ToString();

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
                ApplicationFunction(state, prepared[c]);
                prepared.Remove(c);
            }

            eTag = Guid.NewGuid().ToString();
            return Task.FromResult(eTag);
        }

        private static void ApplicationFunction<S,E>(S state, E @event)
        {
            dynamic s = state;
            dynamic e = @event;
            s.Apply(e);
        }
 
    }
}
