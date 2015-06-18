using Orleans;
using Orleans.Transactions;
using GrainInterfaces;
using System.Threading.Tasks;
using System;
using Orleans.Providers;
using Orleans.Concurrency;

namespace Grains
{
    [Serializable]
    public class YCSBState
    {
        public string Name { get; set; }
    }


    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [Reentrant]
    public class GrainYCSB : TransactionalGrain<YCSBState>, IGrainYCSB
    {
        public Task SetName(string name)
        {
            this.State.Name = name;
            this.SaveState();
            return TaskDone.Done;
        }

        public Task<string> GetName()
        {
            return Task.FromResult<string>(this.State.Name);
        }
    }
}
