using Orleans.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Providers;
using Orleans.Runtime;
using System.Threading;
using Orleans.Serialization;
using System.IO;

namespace GeoBenchmarks.Common.Runtime
{
    class SimulationStorageProvider : IStorageProvider
    {
        public Logger Log { get; private set; }

        public string Name { get; private set; }

        /// <inheritdoc/>
        protected virtual string GetLoggerName()
        {
            return string.Format("SimulatedStorage");
        }

        private static int counter; // used for constructing a unique id
        private int id;
        private System.Diagnostics.Stopwatch stopwatch;
        private SerializationManager sm;

        public Task Init(string name, IProviderRuntime providerRuntime, IProviderConfiguration config)
        {
            this.Name = name;
            id = Interlocked.Increment(ref counter); // unique id for this provider; matters only for tracing

            Log = providerRuntime.GetLogger(GetLoggerName());

            Log.Info($"Init {GetType().Name}: Name={Name}");

            sm = (SerializationManager) providerRuntime.ServiceProvider.GetService(typeof(SerializationManager));

            return Task.CompletedTask;

            
        }

 

        public Task Close()
        {
            Log.Info("Close {1}: Name={0}", Name, GetType().Name);
            return Task.CompletedTask;
        }

        public async Task ReadStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            if (Log.IsVerbose2)
            {
                Log.Verbose2($"start load, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);


            if (Log.IsVerbose2)
            {
                stopwatch.Stop();
                Log.Verbose2($"end load, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }
        }

        public async Task WriteStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            if (Log.IsVerbose2)
            {
                Log.Verbose2($"start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            // to be fair, we have to simulate CPU load somewhat by serializing the written state
            if (RuntimeConfiguration.Instance.ModelSerialization)
            {
                var bytes = sm.SerializeToByteArray(grainState.State);
            }

            // then we add a configured delay
            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);


            if (Log.IsVerbose2)
            {
                stopwatch.Stop();
                Log.Verbose2($"end store, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }
        }

        public async Task ClearStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            if (Log.IsVerbose2)
            {
                Log.Verbose2($"start clear, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            if (Log.IsVerbose2)
            {
                stopwatch.Stop();
                Log.Verbose2($"end clear, elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }
        }
    }
}
