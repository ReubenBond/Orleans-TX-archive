using Orleans;
using Orleans.Transactions;
using GrainInterfaces;
using System.Threading.Tasks;
using System;
using Orleans.Providers;
using System.Collections.Generic;

namespace Grains
{
    public class FooState : GrainState
    {
        public string Name { get; set; }

        public byte[] Payload { get; set; }

        public FooState()
        {
            Payload = new byte[102];
        }

        public override IDictionary<string, object> AsDictionary()
        {
            Dictionary<string, object> dict = new Dictionary<string, object>();
            dict["Name"] = Name;
            dict["Payload"] = Payload;
            return dict;
        }

        public override void SetAll(IDictionary<string, object> values)
        {
            if (values == null)
            {
                Name = null;
                Payload = null;
                Etag = null;
            }

            foreach (var key in values.Keys)
            {
                if (key == "Name")
                    Name = (string) values["Name"];
                else if (key == "Payload")
                    Payload = (byte[])values["Payload"];
            }
        }
    }


    [StorageProvider(ProviderName = "ShardedAzureStore")]
    public class ControlGrainYCSB : Grain<FooState>, IControlGrainYCSB
    {
        public async Task SetName(string name)
        {
            Exception error = null;
            this.State.Name = name;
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

        public Task GetName()
        {
            return TaskDone.Done;
        }
    }
}
