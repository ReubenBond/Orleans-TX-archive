using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Runtime.Configuration;
using Orleans.Storage;

namespace GeoBenchmarks.Common.Providers
{
    public class SimulationTransactionalStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
        public SimulationTransactionalStorage()
        {
        }

        public Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            return Task.CompletedTask;
        }

        public const int millisecondsDelay = 10;

        public async Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            await Task.Delay(millisecondsDelay);

            return new TransactionalStorageLoadResponse<S, E>()
            {
                StableState = new S(),
                PreparedEvents = new Dictionary<string, E>(),
                JsonMetaData = null,
                ETag = "etag"
            };
        }

        public async Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, E> prepare, List<string> confirm, HashSet<string> cancel)
        {
            if (expectedETag != "etag")
                throw new InconsistentStateException();

            await Task.Delay(millisecondsDelay);

            return "etag";
        }
    }
}
