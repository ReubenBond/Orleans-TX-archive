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
    public class IndexState
    {
        public Dictionary<IGrainIndexed, bool> Table { get; set; }

        public IndexState()
        {
            Table = new Dictionary<IGrainIndexed, bool>();
        }
    }

    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [ActivationCountBasedPlacement]
    [Reentrant]
    public class GrainIndex : TransactionalGrain<IndexState>, IGrainIndex
    {
        public async Task AddGrain(IGrainIndexed g)
        {
            (await this.State).Table[g] = true;
            await SaveState();
        }

        public async Task RemoveGrain(IGrainIndexed g)
        {
            (await this.State).Table.Remove(g);
            await SaveState();
        }
    }
}
