using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.LogConsistency;
using Orleans.Runtime;
using Orleans.Storage;
using System.Threading;
using Orleans.Providers;

namespace GeoBenchmarks.Common.Runtime
{
    /// <summary>
    /// A log-consistency provider that does not store or replicate anything and commits all updates instantly.
    /// </summary>
    public class SimulationLogConsistencyProvider : ILogConsistencyProvider
    {
        /// <inheritdoc/>
        public string Name { get; private set; }

        /// <inheritdoc/>
        public Logger Log { get; private set; }


        public const string DelayMillisecondsPropertyName = "DelayMilliseconds";

        private int delayMilliseconds;


        /// <inheritdoc/>
        public bool UsesStorageProvider
        {
            get
            {
                return false;
            }
        }

        private static int counter; // used for constructing a unique id
        private int id;

        /// <inheritdoc/>
        protected virtual string GetLoggerName()
        {
            return string.Format("SimulatedStorage");
        }

        /// <summary>
        /// Init method
        /// </summary>
        /// <param name="name">Consistency provider name</param>
        /// <param name="providerRuntime">Provider runtime</param>
        /// <param name="config">Provider config</param>
        public Task Init(string name, IProviderRuntime providerRuntime, IProviderConfiguration config)
        {
            Name = name;
            id = Interlocked.Increment(ref counter); // unique id for this provider; matters only for tracing

            if (config.Properties.TryGetValue(DelayMillisecondsPropertyName, out string value))
                delayMilliseconds = int.Parse(value);

            Log = providerRuntime.GetLogger(GetLoggerName());
            Log.Info("Init {2} (Severity={0}) delayMilliseconds={1}", Log.SeverityLevel, delayMilliseconds, GetType().Name);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Close method
        /// </summary>
        public Task Close()
        {
            Log.Info("Close {1}: Name={0}", Name, GetType().Name);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Make log view adaptor 
        /// </summary>
        /// <typeparam name="TView">The type of the view</typeparam>
        /// <typeparam name="TEntry">The type of the log entries</typeparam>
        /// <param name="hostGrain">The grain that is hosting this adaptor</param>
        /// <param name="initialState">The initial state for this view</param>
        /// <param name="grainTypeName">The type name of the grain</param>
        /// <param name="services">Runtime services for multi-cluster coherence protocols</param>
        public ILogViewAdaptor<TView, TEntry> MakeLogViewAdaptor<TView, TEntry>(ILogViewAdaptorHost<TView, TEntry> hostGrain, TView initialState, string grainTypeName, IStorageProvider storageProvider, ILogConsistencyProtocolServices services)
            where TView : class, new()
            where TEntry : class
        {
            return new SimulationLogViewAdaptor<TView, TEntry>(hostGrain, initialState, storageProvider, grainTypeName, services, delayMilliseconds);
        }

    }

}