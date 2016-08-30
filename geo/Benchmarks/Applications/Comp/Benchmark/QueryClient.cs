using Comp.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    class QueryClient : BaseClient
    {
        public override Task<Dictionary<int, int>> Initialize()
        {
            return computation();
        }

        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            stopwatch.Restart();

            await computation().ConfigureAwait(false);

            var time1 = stopwatch.Elapsed;
            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
        }
    }
}
