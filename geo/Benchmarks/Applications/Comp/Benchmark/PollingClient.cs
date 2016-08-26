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
    public class PollingClient : IClient
    {

        public async Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            IEnumerable<IItemGrain> deps,
            Func<Task<Dictionary<int,int>>> computation, 
            TimeSpan pollperiod)
        {
            this.clientnumber = clientnumber;
            this.computation = computation;
       
            stopwatch = new Stopwatch();

            var result = await computation().ConfigureAwait(false);

            var bg = PeriodicTask(pollperiod); // don't await - it runs in background

            return result;
        }

        public async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            stopwatch.Restart();

            await item.Update(clientnumber, count).ConfigureAwait(false); ;

            var time1 = stopwatch.Elapsed;
            var time2 = await promise.Task.ConfigureAwait(false); ;

            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time2);
        }

        // number and count are used to tag item updates
        private int clientnumber;
        private int count;
        private Func<Task<Dictionary<int, int>>> computation;

        private CancellationTokenSource ctokensource = new CancellationTokenSource();
        private TaskCompletionSource<Exception> completed = new TaskCompletionSource<Exception>();

        TaskCompletionSource<TimeSpan> promise;
        private Stopwatch stopwatch;

        public int Count { get { return count; } }

        public async Task<Dictionary<int, int>> Poll()
        {
            var result = await computation().ConfigureAwait(false);

            int c;
            if (result.TryGetValue(clientnumber, out c) && c == count)
            {
                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }

            return result;
        }

        public async Task PeriodicTask(TimeSpan pollperiod)
        {
            try
            {
                while (!ctokensource.Token.IsCancellationRequested)
                {
                    await Task.Delay(pollperiod, ctokensource.Token).ConfigureAwait(false); ;

                    var result = await computation().ConfigureAwait(false); ;
                    int c;
                    if (result.TryGetValue(clientnumber, out c) && c == count)
                    {
                        // we have received our own tag
                        promise.TrySetResult(stopwatch.Elapsed);
                    }
                }

                completed.SetResult(null);
            }
            catch (TaskCanceledException)
            {
                // counts as normal termination
                completed.SetResult(null);
            }
            catch (Exception e)
            {
                completed.SetException(e);
            }
        }

        public Task ShutDown()
        {
            ctokensource.Cancel();
            return completed.Task;
        }

    }
}
