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
    public class MyState2PL : GrainState
    {
        public long Value { get; set; }

        public MyState2PL()
        {
            Value = 0;
        }
    }

    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [ActivationCountBasedPlacement]
    public class GrainIndexed2PL : Grain<MyState2PL>, IGrainIndexed2PL
    {
        public Task<long> GetValue()
        {
            return Task.FromResult<long>(this.State.Value);
        }

        public async Task SetValue(long v)
        {
            Task oldRemoval = TaskDone.Done;
            Task newAddition = TaskDone.Done;
            long k = this.GetPrimaryKeyLong();
            IGrainIndex2PL old = base.GrainFactory.GetGrain<IGrainIndex2PL>(k + 2000);
            oldRemoval = old.RemoveGrain(this);

            IGrainIndex2PL nw = base.GrainFactory.GetGrain<IGrainIndex2PL>(k);
            newAddition = nw.AddGrain(this);

            await oldRemoval;
            await newAddition;
            Exception error = null;
            try
            {
                await Task.WhenAll(old.Save(), nw.Save(), this.WriteStateAsync());
                await Task.WhenAll(old.Save(), nw.Save(), this.WriteStateAsync());
            } catch (Exception e)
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
