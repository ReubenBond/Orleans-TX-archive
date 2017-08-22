using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Runtime.Configuration;
using Orleans.Storage;
using Orleans.Runtime;

namespace GeoBenchmarks.Common.Runtime
{
    public class SimulationTransactionalStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
        where E : class
    {
        public SimulationTransactionalStorage(Factory<string, Logger> logFactory)
        {
            this.logFactory = logFactory;
        }

        private Grain grain;
        private Factory<string, Logger> logFactory;
        private Logger logger;

        public Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            this.grain = grain;
            logger = logFactory("SimulationTransactionalStorage");
            return Task.CompletedTask;
        }

        public async Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            if (logger.IsVerbose2)
            {
                logger.Verbose2($"start load, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay);

            var result = new TransactionalStorageLoadResponse<S, E>()
            {
                StableState = new S(),
                PreparedEvents = new Dictionary<string, E>(),
                JsonMetaData = null,
                ETag = "etag"
            };

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"end load, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        private System.Diagnostics.Stopwatch stopwatch;

        public async Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, E> prepare, List<string> confirm, HashSet<string> cancel)
        {

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (expectedETag != "etag")
                throw new InconsistentStateException();

            await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay);

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"end store, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return "etag";
        }
    }
}
