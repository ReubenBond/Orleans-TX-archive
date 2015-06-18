using Orleans;
using Orleans.Transactions;
using GrainInterfaces;
using System.Threading.Tasks;
using System;
using Orleans.Providers;

namespace Grains
{
    public interface FooState : IGrainState
    {
        string Name { get; set; }
    }


    [StorageProvider(ProviderName = "ShardedAzureStore")]
    public class ControlGrainYCSB : Grain<FooState>, IControlGrainYCSB
    {
        public async Task SetName(string name)
        {
            this.State.Name = name;
            await this.State.WriteStateAsync();
            await Task.Delay(20);
        }

        public Task GetName()
        {
            return TaskDone.Done;
        }
    }
}
