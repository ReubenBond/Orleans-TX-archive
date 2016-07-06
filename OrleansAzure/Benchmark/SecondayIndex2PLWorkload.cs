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
    class SecondaryIndex2PLWorkload : IWorkload
    {
        private int grainCount;

        private OperationDescriptor[] operations;

        private long[] grainIds;
        private long[] values;

        long grainIndex = 0;
        long valueIndex = 0;

        public SecondaryIndex2PLWorkload(int readPercent, int grainCount)
        {
            this.grainCount = grainCount;
            grainIds = new long[1000000];
            values = new long[1000000];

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

            r = new Random();
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = r.Next(1, 1000);
            }
        }

        public async Task Warmup()
        {
            List<Task> tasks = new List<Task>();
            for (int i = 0; i < grainCount; i++)
            {
                IGrainIndexed2PL grain = GrainClient.GrainFactory.GetGrain<IGrainIndexed2PL>(i);
                await grain.GetValue();
            }
        }

        public List<OperationDescriptor> GetOperations()
        {
            return new List<OperationDescriptor>(operations);
        }

        private async Task read()
        {
            var grainId = grainIds[Interlocked.Increment(ref grainIndex) % grainIds.Length];
            IGrainIndexed2PL grain = GrainClient.GrainFactory.GetGrain<IGrainIndexed2PL>(grainId);
            await grain.GetValue();
        }

        private async Task write()
        {
            var grainId = grainIds[Interlocked.Increment(ref grainIndex) % grainIds.Length];
            IGrainIndexed2PL grain = GrainClient.GrainFactory.GetGrain<IGrainIndexed2PL>(grainId);
            var value = values[Interlocked.Increment(ref valueIndex) % grainIds.Length];
            await grain.SetValue(value);
        }
    }
}
