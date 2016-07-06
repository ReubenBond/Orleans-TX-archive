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
    class YCSBWorkload : IWorkload
    {
        private int grainCount;

        private OperationDescriptor[] operations;

        private long[] grainIds;

        long index = 0;

        public YCSBWorkload(int readPercent, int grainCount)
        {
            this.grainCount = grainCount;
            grainIds = new long[1000000];

            operations = new OperationDescriptor[2];

            operations[0] = new OperationDescriptor() { Name = "read", FrequencyPercent = readPercent, Operation = read };
            operations[1] = new OperationDescriptor() { Name = "write", FrequencyPercent = 100 - readPercent, Operation = write };
        }

        public void Initialize()
        {
            GrainClient.Initialize();
            Random r = new Random();
            for (int i = 0; i < grainIds.Length; i++)
            {
                grainIds[i] = r.Next(grainCount);
            }
        }

        public async Task Warmup()
        {
            List<Task> tasks = new List<Task>();
            for (int i = 0; i < grainCount; i++)
            {
                IGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IGrainYCSB>(i);
                await grain.GetName();
            }
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task read()
        {
            var grainId = grainIds[Interlocked.Increment(ref index) % grainIds.Length];
            IGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IGrainYCSB>(grainId);
            await grain.GetName();
        }

        private async Task write()
        {
            var grainId = grainIds[Interlocked.Increment(ref index) % grainIds.Length];
            IGrainYCSB grain = GrainClient.GrainFactory.GetGrain<IGrainYCSB>(grainId);
            await grain.SetName("aaaaaaaaaa " + grainId.ToString());
        }
    }
}
