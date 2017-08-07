using Comp.Interfaces;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class QueryClient : BaseClient
    {
        protected override async Task Initialize()
        {
            tags = await Execute();
        }

        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            stopwatch.Restart();

            var res = await Execute();

            var time1 = stopwatch.Elapsed;
            stopwatch.Stop();

            this.tags = res;

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
        }

        protected override Task ShutDown()
        {
            return Task.CompletedTask;
        }
    }
}
