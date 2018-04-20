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
using Orleans.Serialization;

namespace GeoBenchmarks.Common.Runtime
{
    public class SimulationTransactionalStorage<S, E> : ICustomTransactionalStorage<S, E>
        where S : class, new()
    {
        public SimulationTransactionalStorage(Factory<string, Logger> logFactory, string logIdentity, SerializationManager sm)
        {
            this.logFactory = logFactory;
            this.logIdentity = logIdentity;
            this.sm = sm;
        }

        private Grain grain;
        private Factory<string, Logger> logFactory;
        private Logger logger;
        private SerializationManager sm;
        private string logIdentity;

        public Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction)
        {
            this.grain = grain;
            logger = logFactory("SimulatedStorage");
            return Task.CompletedTask;
        }

        public async Task<TransactionalStorageLoadResponse<S, E>> Load()
        {
            if (logger.IsVerbose2)
            {
                logger.Verbose2($"{logIdentity} start load, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (!RuntimeConfiguration.Instance.InitMode)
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
                logger.Verbose2($"{logIdentity} end load, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        private System.Diagnostics.Stopwatch stopwatch;

      

        public async Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, E> prepare, List<string> confirm, HashSet<string> cancel)
        {

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"{logIdentity} start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (expectedETag != "etag")
                throw new InconsistentStateException();

            if (RuntimeConfiguration.Instance.ModelSerialization)
            {
                // to be fair, we simulate CPU load by serializing the written state
                var bytes0 = sm.SerializeToByteArray(jsonMetaData);
                var bytes1 = sm.SerializeToByteArray(prepare);
                var bytes2 = sm.SerializeToByteArray(confirm);
                var bytes3 = sm.SerializeToByteArray(cancel);
            }

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay);

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"{logIdentity} end store, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return "etag";
        }
    }
}
