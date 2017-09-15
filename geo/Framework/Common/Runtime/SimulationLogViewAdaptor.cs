using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.LogConsistency;
using Orleans.Storage;
using Orleans.EventSourcing.Common;
using Orleans.Runtime;
using Orleans.MultiCluster;

namespace GeoBenchmarks.Common.Runtime
{
    /// <summary>
    /// A log view adaptor that does not store or replicate anything and commits all updates instantly.
    ///<para>
    /// Used for performance investigations. 
    /// </para>
    /// </summary>
    /// <typeparam name="TLogView">Type of log view</typeparam>
    /// <typeparam name="TLogEntry">Type of log entry</typeparam>
    internal class SimulationLogViewAdaptor<TLogView, TLogEntry> : ILogViewAdaptor<TLogView, TLogEntry> where TLogView : class, new() where TLogEntry : class
    {
        /// <summary>
        /// Initialize a StorageProviderLogViewAdaptor class
        /// </summary>
        public SimulationLogViewAdaptor(ILogViewAdaptorHost<TLogView, TLogEntry> host, TLogView initialState, IStorageProvider globalStorageProvider, string grainTypeName, ILogConsistencyProtocolServices services, int millisecondsDelay)
        {
            this.host = host;
            this.state = initialState ?? new TLogView();
            this.millisecondsDelay = millisecondsDelay;
        }

        private readonly ILogViewAdaptorHost<TLogView, TLogEntry> host;
        private readonly TLogView state;
        private int version;
        private int millisecondsDelay;

        public TLogView TentativeView => state;

        public TLogView ConfirmedView => state;

        public int ConfirmedVersion => version;

        public IEnumerable<TLogEntry> UnconfirmedSuffix => new TLogEntry[0];

        public IEnumerable<ConnectionIssue> UnresolvedConnectionIssues => new ConnectionIssue[0];

        public Task ConfirmSubmittedEntries()
        {
            return Task.Delay(millisecondsDelay);
        }

        public void DisableStatsCollection()
        {
            throw new NotImplementedException();
        }

        public void EnableStatsCollection()
        {
            throw new NotImplementedException();
        }

        public LogConsistencyStatistics GetStats()
        {
            throw new NotImplementedException();
        }

        public Task OnMultiClusterConfigurationChange(MultiClusterConfiguration next)
        {
            return Task.CompletedTask;
        }

        public Task<ILogConsistencyProtocolMessage> OnProtocolMessageReceived(ILogConsistencyProtocolMessage payload)
        {
            return Task.FromResult<ILogConsistencyProtocolMessage>(null);
        }

        public Task PostOnActivate()
        {
            return Task.CompletedTask;
        }

        public Task PostOnDeactivate()
        {
            return Task.CompletedTask;
        }

        public Task PreOnActivate()
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<TLogEntry>> RetrieveLogSegment(int fromVersion, int toVersion)
        {
            throw new NotImplementedException();
        }

        public void Submit(TLogEntry entry)
        {
            host.UpdateView(state, entry);
            version++;
        }

        public void SubmitRange(IEnumerable<TLogEntry> entries)
        {
            foreach (var entry in entries)
            {
                host.UpdateView(state, entry);
                version++;
            }
        }

        public Task Synchronize()
        {
            return Task.Delay(millisecondsDelay);
        }

        public async Task<bool> TryAppend(TLogEntry entry)
        {
            host.UpdateView(state, entry);
            version++;

            await Task.Delay(millisecondsDelay).ConfigureAwait(false);

            return true;
        }

        public async Task<bool> TryAppendRange(IEnumerable<TLogEntry> entries)
        {
            foreach (var entry in entries)
            {
                host.UpdateView(state, entry);
                version++;
            }

            await Task.Delay(millisecondsDelay).ConfigureAwait(false);

            return true;
        }
    }
}
