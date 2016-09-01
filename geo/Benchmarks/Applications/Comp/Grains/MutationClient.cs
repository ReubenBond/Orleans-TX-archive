using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class MutationClient : BaseClient
    {
        public override Task<Dictionary<int, int>> Initialize()
        {
            return Execute();
        }

        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            stopwatch.Restart();

            await item.Update(clientnumber, count).ConfigureAwait(false); ;

            var time1 = stopwatch.Elapsed;
            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
        }
    }
}
