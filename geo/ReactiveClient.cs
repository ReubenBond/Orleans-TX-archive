using Comp.Interfaces;
using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public class ReactiveClient : IClient, IItemListener
    {
        IEnumerable<IItemGrain> Deps;

        public async Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            IEnumerable<IItemGrain> deps,
            Func<Task<Dictionary<int, int>>> computation,
            TimeSpan pollperiod,
            CancellationToken ctoken)
        {
            this.clientnumber = clientnumber;
            this.computation = computation;
            stopwatch = new Stopwatch();

            Deps = deps;
            var result = await Subscribe();

            return result;
        }

        public async Task<Dictionary<int, int>> Subscribe()
        {
            
            Orleans.GrainClient.
            var o = await Orleans.GrainClient.GrainFactory.CreateObjectReference<IItemListener>(this);
            var tasks = Deps.Select((item) => item.Subscribe(o));
            var items = await Task.WhenAll(tasks);
            var results = new Dictionary<int, int>();
            foreach (var item in items)
                results.Merge(item);
            return results;
        }

        // called by a dependency item when it has been mutated
        public void ReceiveResult(Dictionary<int, int> result)
        {
            int c;
            if (result.TryGetValue(clientnumber, out c) && c == count)
            {
                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }
        }


        public async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            stopwatch.Restart();

            await item.Update(clientnumber, count);

            var time1 = stopwatch.Elapsed;
            var time2 = await promise.Task;

            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time2);
        }

        // number and count are used to tag item updates
        private int clientnumber;
        private int count;
        private Func<Task<Dictionary<int, int>>> computation;

        TaskCompletionSource<TimeSpan> promise;
        private Stopwatch stopwatch;

        public int Count { get { return count; } }

    }
}
