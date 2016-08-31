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
    public abstract class BaseClient : IClient
    {

        public abstract Task<Dictionary<int, int>> Initialize();

        public async Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            IEnumerable<IItemGrain> deps,
            Func<Task<Dictionary<int, int>>> computation,
            TimeSpan pollperiod)
        {
            this.clientnumber = clientnumber;
            this.computation = computation;
            this.deps = deps;
            this.pollperiod = pollperiod;

            stopwatch = new Stopwatch();

            var result = await Initialize().ConfigureAwait(false);

            return result;
        }

        public virtual async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            var cts = new CancellationTokenSource();
            cts.CancelAfter(2000);

            stopwatch.Restart();

            await item.Update(clientnumber, count).ConfigureAwait(false); ;

            var time1 = stopwatch.Elapsed;
            TimeSpan time2;
            try
            {
                time2 = await promise.Task.WithCancellation(cts.Token).ConfigureAwait(false);
            } catch (System.OperationCanceledException e)
            {
                time2 = TimeSpan.FromSeconds(0);
            }
            

            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time2);
        }

        // number and count are used to tag item updates
        protected int clientnumber;
        protected int count;
        protected Func<Task<Dictionary<int, int>>> computation;
        protected IEnumerable<IItemGrain> deps;
        protected TimeSpan pollperiod;

        protected CancellationTokenSource ctokensource = new CancellationTokenSource();
        protected TaskCompletionSource<Exception> completed = new TaskCompletionSource<Exception>();

        protected TaskCompletionSource<TimeSpan> promise;
        protected Stopwatch stopwatch;

        public int Count { get { return count; } }


        public void HandleResult(Dictionary<int, int> result)
        {
            int c;
            if (result.TryGetValue(clientnumber, out c) && c >= count)
            {
                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }
        }


        public virtual Task ShutDown()
        {
            ctokensource.Cancel();
            return TaskDone.Done;
            //return completed.Task;
        }

    }
}
