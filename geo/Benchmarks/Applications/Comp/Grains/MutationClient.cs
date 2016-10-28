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
    /// <summary>
    /// Mutates without propagation.
    /// </summary>
    [Serializable]
    public class MutationClient : BaseClient
    {
        protected override async Task Initialize()
        {
            tags = await Execute();
        }

        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            stopwatch.Restart();

            await item.Update(viewnumber, count);

            var time1 = stopwatch.Elapsed;
            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
        }

        protected override Task ShutDown()
        {
            return TaskDone.Done;
        }

        protected override Task Subscribe()
        {
            return TaskDone.Done;
        }

        protected override Task UnSubscribe()
        {
            return TaskDone.Done;
        }
    }
}
