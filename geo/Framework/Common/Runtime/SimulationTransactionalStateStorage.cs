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
    public class SimulationTransactionalStateStorage<S> : ITransactionalStateStorage<S>
        where S : class, new()
    {
        public SimulationTransactionalStateStorage(Factory<string, Logger> logFactory, string logIdentity, SerializationManager sm)
        {
            this.logFactory = logFactory;
            this.logIdentity = logIdentity;
            this.sm = sm;
        }

        private Factory<string, Logger> logFactory;
        private Logger logger;
        private SerializationManager sm;
        private string logIdentity;

      
        public async Task<TransactionalStorageLoadResponse<S>> Load(string stateName)
        {
            if (logger == null)
                logger = logFactory("SimulatedStorage");

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"{logIdentity} start load, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay);

            var result = new TransactionalStorageLoadResponse<S>()
            {
                CommittedState = new S(),
                Metadata = null,
                ETag = "etag",
                PendingStates = new List<PendingTransactionState<S>>()
            };

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"{logIdentity} end load, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        public async Task<string> Store(string stateName, string expectedETag, string metadata, List<PendingTransactionState<S>> statesToPrepare, long? commitUpTo, long? abortAfter)
        {
            if (logger == null)
                logger = logFactory("SimulatedStorage");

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
                // to be fair, we simulate CPU load somewhat by serializing the written state
                var bytes0 = sm.SerializeToByteArray(metadata);
                var bytes1 = sm.SerializeToByteArray(statesToPrepare);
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

       

        private System.Diagnostics.Stopwatch stopwatch;



      
    }
}
