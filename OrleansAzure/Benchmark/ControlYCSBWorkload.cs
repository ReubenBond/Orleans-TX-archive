using GrainInterfaces;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Benchmark
{
    class ControlYCSBWorkload : IWorkload
    {
        private int grainCount;

        private OperationDescriptor[] operations;

        long index = 0;

        public ControlYCSBWorkload(int readPercent, int grainCount)
        {
            this.grainCount = grainCount;

            operations = new OperationDescriptor[2];

            operations[0] = new OperationDescriptor() { Name = "read", FrequencyPercent = readPercent, Operation = read };
            operations[1] = new OperationDescriptor() { Name = "write", FrequencyPercent = 100 - readPercent, Operation = write };
        }

        public void Initialize()
        {
            GrainClient.Initialize();
        }

        public async Task Warmup()
        {
            List<Task> tasks = new List<Task>();
            for (int i = 0; i < grainCount; i++)
            {
                IControlGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IControlGrainYCSB>(i);
                await grain.SetName("aaaaaaaaaa");
            }
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task read()
        {
            var grainId = Interlocked.Increment(ref index) % grainCount;
            IControlGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IControlGrainYCSB>(grainId);
            await grain.GetName();
        }

        private async Task write()
        {
            var grainId = Interlocked.Increment(ref index) % grainCount;
            IControlGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IControlGrainYCSB>(grainId);
            await grain.SetName("aaaaaaaaaa " + grainId.ToString());
        }
    }
}
