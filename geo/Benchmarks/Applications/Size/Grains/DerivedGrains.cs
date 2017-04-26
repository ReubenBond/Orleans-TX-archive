using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Providers;
using Orleans.Concurrency;
using Orleans.MultiCluster;
using Size.Interfaces;
using GeoBenchmarks.Common;

namespace Size.Grains
{


    [StatelessWorker]
    public class StatelessBaseline : VolatileSizeGrain
    {
    }

    [OneInstancePerCluster]
    public class VolatileBaseline : VolatileSizeGrain
    {
    }

    [OneInstancePerCluster]
    public class VolatileBaselineForward : ForwardGrain
    {
        protected override string ClassName { get { return typeof(VolatileBaseline).FullName; } }
    }


    [OneInstancePerCluster]
    [StorageProvider(ProviderName = "GlobalStore")]
    public class PersistentBaseline : PersistentSizeGrainBase
    {
    }

    [OneInstancePerCluster]
    public class PersistentExplicitBaseline : CustomPersistentBaseline
    {
    }

    [StatelessWorker]
    public class PersistentDirectBaseline : CustomPersistentBaseline
    {
        public override bool CacheReads { get { return false; } }
    }

    [GlobalSingleInstance]
    public class VolatileSingleInstance : VolatileSizeGrain
    {
    }

    [GlobalSingleInstance]
    [StorageProvider(ProviderName = "GlobalStore")]
    public class PersistentSingleInstance : PersistentSizeGrainBase
    {
    }

    public class SizeGrainUsingGlobalOps : ReplicatedSizeGrain, ISizeGrain
    {
        public async Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
            //using (new TraceInterval("ReadGlobal", (int)this.GetPrimaryKeyLong()))
                return await ReadAsync(length, deactivate_threshold, true);
        }
        public async Task<bool> Write(Byte[] payload, int deactivate_threshold = int.MaxValue, bool startcollecting = false)
        {
            //using (new TraceInterval("WriteGlobal", (int) this.GetPrimaryKeyLong()))
            var result = await WriteAsync(payload, deactivate_threshold, true);

            if (startcollecting)
            {
                Util.Assert(!collecting);
                collecting = true;
                this.EnableStatsCollection();
            }

            return result;
        }

        private bool collecting;

        public async Task<bool> Edit(Byte[] payload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
            //using (new TraceInterval("EditGlobal", (int)this.GetPrimaryKeyLong()))
                return await EditAsync(payload, size, offset, deactivate_threshold, true);
        }

        public Task<StatResult> Collect()
        {
            Util.Assert(collecting);
            collecting = false;
            var r = this.GetStats();
            this.DisableStatsCollection();
            return Task.FromResult(new StatResult()
            {
                eventCounters = r.EventCounters,
                stabilizationLatenciesInMsecs = r.StabilizationLatenciesInMsecs.Select(d => (float) d).ToList()
            });
        }
    }

    public class SizeGrainUsingLocalOps : ReplicatedSizeGrain, ISizeGrain
    {
        public async Task<ReadResponse> Read(int length, int deactivate_threshold = int.MaxValue)
        {
            //using (new TraceInterval("ReadLocal", (int)this.GetPrimaryKeyLong()))
                return await ReadAsync(length, deactivate_threshold, false);
        }
        public async Task<bool> Write(Byte[] payload, int deactivate_threshold = int.MaxValue, bool startcollecting=false)
        {
            //using (new TraceInterval("WriteLocal", (int)this.GetPrimaryKeyLong()))
            var result = await WriteAsync(payload, deactivate_threshold, false);

            if (startcollecting)
            {
                Util.Assert(!collecting);
                collecting = true;
                this.EnableStatsCollection();
            }

            return result;
        }

        private bool collecting;

        public async Task<bool> Edit(Byte[] payload, int size, int offset, int deactivate_threshold = int.MaxValue)
        {
            //using (new TraceInterval("EditLocal", (int)this.GetPrimaryKeyLong()))
                return await EditAsync(payload, size, offset, deactivate_threshold, false);
        }

        public Task<StatResult> Collect()
        {
            Util.Assert(collecting);
            collecting = false;
            var r = this.GetStats();
            this.DisableStatsCollection();
            return Task.FromResult(new StatResult()
            {
                eventCounters = r.EventCounters,
                stabilizationLatenciesInMsecs = r.StabilizationLatenciesInMsecs.Select(d => (float)d).ToList()
            });
        }

    }

    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [OneInstancePerCluster]
    [Reentrant]
    public class PersistentReplicatedGlobalOps : SizeGrainUsingGlobalOps 
    {

    }

    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [OneInstancePerCluster]
    [Reentrant]
    public class PersistentReplicatedLocalOps : SizeGrainUsingLocalOps
    {

    }


    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [Reentrant]
    [GlobalSingleInstance]
    public class PersistentSingleInstanceGlobalOps : SizeGrainUsingGlobalOps
    {

    }

    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [Reentrant]
    [GlobalSingleInstance]
    public class PersistentSingleInstanceLocalOps : SizeGrainUsingLocalOps
    {

    }


    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [Reentrant]
    public class PersistentSharedStorageGlobalOps2 : SizeGrainUsingGlobalOps
    {

    }

    [LogConsistencyProvider(ProviderName = "StateStorage")]
    [StorageProvider(ProviderName = "GlobalStore")]
    [Reentrant]
    public class PersistentSharedStorageLocalOps2 : SizeGrainUsingLocalOps
    {

    }


#if OnGeoBranch

    [LogConsistencyProvider(ProviderName = "SCMemory")]
    [Reentrant]
    public class VolatileStateLeaderGlobalOps : SizeGrainUsingGlobalOps
    {

    }

    [LogConsistencyProvider(ProviderName = "SCMemory")]
    [Reentrant]
    public class VolatileStateLeaderLocalOps : SizeGrainUsingLocalOps
    {

    }


    public abstract class SizeGrainUsingGlobalOpsLeader : SizeGrainUsingGlobalOps,
       Orleans.Providers.Replication.ISpecifiesLeaderCluster
    {
        public string GetLeaderCluster(MultiClusterConfiguration config)
        {
            return config.Clusters[(int)(this.GetPrimaryKeyLong() % config.Clusters.Count)];
        }
    }
    public abstract class SizeGrainUsingLocalOpsLeader : SizeGrainUsingLocalOps,
          Orleans.Providers.Replication.ISpecifiesLeaderCluster
    {
        public string GetLeaderCluster(MultiClusterConfiguration config)
        {
            return config.Clusters[(int)(this.GetPrimaryKeyLong() % config.Clusters.Count)];
        }
    }


    [LogConsistencyProvider(ProviderName = "OpMemory")]
    [Reentrant]
    public class VolatileOpLeaderGlobalOps : SizeGrainUsingGlobalOpsLeader
    {

    }

    [LogConsistencyProvider(ProviderName = "OpMemory")]
    [Reentrant]
    public class VolatileOpLeaderLocalOps : SizeGrainUsingLocalOpsLeader
    {

    }

    [LogConsistencyProvider(ProviderName = "SharedMemory")]
    [Reentrant]
    public class VolatileSharedMemoryGlobalOps : SizeGrainUsingGlobalOpsLeader
    {

    }

    [LogConsistencyProvider(ProviderName = "SharedMemory")]
    [Reentrant]
    public class VolatileSharedMemoryLocalOps : SizeGrainUsingLocalOpsLeader
    {

    }


    [LogConsistencyProvider(ProviderName = "OpMemory")]
    [Reentrant]
    public class VolatileReplicatedGlobalOps : SizeGrainUsingGlobalOps,
       Orleans.Providers.Replication.ISpecifiesLeaderCluster
    {
        public string GetLeaderCluster(MultiClusterConfiguration config)
        {
            return config.Clusters[0];
        }
    }

    [LogConsistencyProvider(ProviderName = "OpMemory")]
    [Reentrant]
    public class VolatileReplicatedLocalOps : SizeGrainUsingLocalOps,
       Orleans.Providers.Replication.ISpecifiesLeaderCluster
    {
        public string GetLeaderCluster(MultiClusterConfiguration config)
        {
            return config.Clusters[0];
        }
    }

    #endif


}

