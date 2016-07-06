using Orleans;
using Orleans.Transactions;
using GrainInterfaces;
using System.Threading.Tasks;
using System;
using Orleans.Providers;
using Orleans.Concurrency;
using Orleans.Placement;

namespace Grains
{
    [Serializable]
    public class YCSBState
    {
        public string Name { get; set; }

        public byte[] Payload { get; set; }

        public YCSBState()
        {
            Payload = new byte[1024];
        }
    }


    [StorageProvider(ProviderName = "ShardedAzureStore")]
    [ActivationCountBasedPlacement]
    [Reentrant]
    public class GrainYCSB : TransactionalGrain<YCSBState>, IGrainYCSB
    {
        public async Task SetName(string name)
        {
            (await this.State).Name = name;
            await this.SaveState();
            //return TaskDone.Done;
        }

        public async Task<string> GetName()
        {
            return (await this.State).Name;
            
        }
    }
}
