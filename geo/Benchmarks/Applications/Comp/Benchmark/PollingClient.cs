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
    public class PollingClient : IClient
    {

        public async Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            IEnumerable<IItemGrain> deps,
            Func<Task<Dictionary<int,int>>> computation, 
            TimeSpan pollperiod, 
            CancellationToken ctoken)
        {
            this.clientnumber = clientnumber;
            this.computation = computation;
            stopwatch = new Stopwatch();

            var result = await computation();

            var bg = PeriodicTask(pollperiod, ctoken); // don't await - it runs in background

            return result;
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

        public int Count {  get { return count; } }

        public async Task<Dictionary<int, int>> Poll()
        {
            var result = await computation();

            int c;
            if (result.TryGetValue(clientnumber, out c) && c == count)
            {
                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }

            return result;
        }

        public async Task PeriodicTask(TimeSpan pollperiod, CancellationToken ctoken)
        {
            try
            {
                while (!ctoken.IsCancellationRequested)
                {
                    await Task.Delay(pollperiod, ctoken);

                    var result = await computation();

                    int c;
                    if (result.TryGetValue(clientnumber, out c) && c == count)
                    {
                        // we have received our own tag
                        promise.TrySetResult(stopwatch.Elapsed);
                    }
                }
            }
            catch (TaskCanceledException)
            {
            }
        }

    }
}
