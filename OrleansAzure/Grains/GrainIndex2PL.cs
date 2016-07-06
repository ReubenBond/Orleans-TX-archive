using Orleans;
using Orleans.Transactions;
using GrainInterfaces;
using System.Threading.Tasks;
using System;
using Orleans.Providers;
using System.Collections.Generic;
using Orleans.Placement;
using Orleans.Concurrency;

namespace Grains
{
    [Serializable]
    public class IndexState2PL : GrainState
    {
        public Dictionary<IGrainIndexed2PL, bool> Table { get; set; }

        public IndexState2PL()
        {
            Table = new Dictionary<IGrainIndexed2PL, bool>();
        }
    }

    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [ActivationCountBasedPlacement]
    [Reentrant]
    public class GrainIndex2PL : Grain<IndexState2PL>, IGrainIndex2PL
    {
        public Task AddGrain(IGrainIndexed2PL g)
        {
            this.State.Table[g] = true;
            return TaskDone.Done;
        }

        public Task RemoveGrain(IGrainIndexed2PL g)
        {
            this.State.Table.Remove(g);
            return TaskDone.Done;
        }

        public async Task Save()
        {
            Exception error = null;
            try
            {
                await this.WriteStateAsync();
            }
            catch (Exception e)
            {
                error = e;
            }

            if (error != null)
            {
                await this.ReadStateAsync();
                throw error;
            }
        }
    }
}
