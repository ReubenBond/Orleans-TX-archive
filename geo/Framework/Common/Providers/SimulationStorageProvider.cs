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

namespace GeoBenchmarks.Common.Providers
{
    class SimulationStorageProvider : IStorageProvider
    {
        public Logger Log { get; private set; }

        public string Name { get; private set; }

        public const string DelayMillisecondsPropertyName = "DelayMilliseconds";

        private int delayMilliseconds;

        /// <inheritdoc/>
        protected virtual string GetLoggerName()
        {
            return string.Format("LogViews.{0}.{1}", GetType().Name, id);
        }

        private static int counter; // used for constructing a unique id
        private int id;

        public Task Init(string name, IProviderRuntime providerRuntime, IProviderConfiguration config)
        {
            this.Name = name;
            id = Interlocked.Increment(ref counter); // unique id for this provider; matters only for tracing

            Log = providerRuntime.GetLogger(GetLoggerName());

            string value;
            if (config.Properties.TryGetValue(DelayMillisecondsPropertyName, out value))
                delayMilliseconds = int.Parse(value);

            Log.Info("Init: Name={0} DelayMilliseconds={1}", Name, delayMilliseconds);

            return Task.CompletedTask;
        }


        private Task InsertDelay()
        {
            if (delayMilliseconds > 0)
                return Task.Delay(delayMilliseconds);
            else
                return Task.CompletedTask;
        }


        public Task Close()
        {
            Log.Info("Close: Name={0}", Name);
            return Task.CompletedTask;
        }

        public async Task ReadStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            await InsertDelay();
        }
        public async Task WriteStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            await InsertDelay();
        }
        public async Task ClearStateAsync(string grainType, GrainReference grainReference, IGrainState grainState)
        {
            await InsertDelay();
        }
    }
}
