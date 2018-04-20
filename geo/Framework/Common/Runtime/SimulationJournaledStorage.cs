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
using Orleans.EventSourcing.CustomStorage;
using Orleans.Serialization;

namespace GeoBenchmarks.Common.Runtime
{

    public class SimulationJournaledStorageProvider : ICustomStorageProvider
    {
        public SimulationJournaledStorageProvider(Factory<string, Logger> logFactory, SerializationManager sm)
        {
            logger = new Lazy<Logger>(() => logFactory("SimulatedStorage"));
            this.sm = sm;
        }

        private Lazy<Logger> logger;
        private SerializationManager sm;

        public ICustomStorageInterface<TState, TEvent> CreateStorageBridge<TState, TEvent>(
            Grain grain,
            string stateName,
            Action<TState, TEvent> applicationFunction)
            where TState: class, new()
        {
            return new SimulationJournaledStorage<TState, TEvent>(logger.Value, sm);
        }
    }

    public class SimulationJournaledStorage<S, E> : ICustomStorageInterface<S, E>
        where S : class, new()
    {
        public SimulationJournaledStorage(Logger logger, SerializationManager sm)
        {
            this.logger = logger;
            this.sm = sm;
        }

        private Logger logger;
        private System.Diagnostics.Stopwatch stopwatch;
        private int version;
        private SerializationManager sm;

        public async Task<KeyValuePair<int, S>> ReadStateFromStorage()
        {
            if (logger.IsVerbose2)
            {
                logger.Verbose2($"start load, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (!RuntimeConfiguration.Instance.InitMode)
            await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            var result = new KeyValuePair<int, S>(0, new S());
            version = 0;

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"end load, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<E> updates, int expectedversion)
        {

            if (logger.IsVerbose2)
            {
                logger.Verbose2($"start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (expectedversion != version)
                return false;

            if (RuntimeConfiguration.Instance.ModelSerialization)
            {
                // to be fair, we have to simulate CPU load somewhat by serializing the written state
                var bytes = sm.SerializeToByteArray(updates);
            }

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            version += updates.Count;

            if (logger.IsVerbose2)
            {
                stopwatch.Stop();
                logger.Verbose2($"end store, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return true;
        }
    }
}
