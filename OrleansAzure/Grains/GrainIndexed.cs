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
    public class MyState
    {
        public long Value { get; set; }

        public MyState()
        {
            Value = 0;
        }
    }

    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [ActivationCountBasedPlacement]
    [Reentrant]
    public class GrainIndexed : TransactionalGrain<MyState>, IGrainIndexed
    {
        public async Task<long> GetValue()
        {
            return (await this.State).Value;
        }

        public async Task SetValue(long v)
        {
            Task oldRemoval = TaskDone.Done;
            Task newAddition = TaskDone.Done;
            long value = (await this.State).Value;
            if (value != 0)
            {
                IGrainIndex old = base.GrainFactory.GetGrain<IGrainIndex>(value);
                oldRemoval = old.RemoveGrain(this);
            }

            (await this.State).Value = v;
            await SaveState();

            if (v != 0)
            {
                IGrainIndex nw = base.GrainFactory.GetGrain<IGrainIndex>(v);
                newAddition = nw.AddGrain(this);
            }

            await oldRemoval;
            await newAddition;
        }
    }
}
