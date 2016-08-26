using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using Orleans.Reactive;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public class ReactiveClient : IClient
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

            var comp = GrainClient.GrainFactory.StartReactiveComputation(computation);
            var it = comp.GetResultEnumerator();
            var result = await it.NextResultAsync();
            return result;
        }

        private async void ListenForResults(IResultEnumerator<Dictionary<int, int>> it)
        {
            while (running)
            {
                var result = await it.NextResultAsync();
                HandleResult(result);
            }
        }

        private void HandleResult(Dictionary<int, int> result)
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
        private bool running = true;
        private int clientnumber;
        private int count;
        private Func<Task<Dictionary<int, int>>> computation;

        TaskCompletionSource<TimeSpan> promise;
        private Stopwatch stopwatch;

        public int Count { get { return count; } }

    }
}
