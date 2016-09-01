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
    public abstract class BaseClient : Grain, IClient
    {

        public abstract Task<Dictionary<int, int>> Initialize();

        public async Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            bool runsInSilo,
            DepMode depmode,
            IItemGrain[] deps,
            TimeSpan pollperiod)
        {
            this.clientnumber = clientnumber;
            this.pollperiod = pollperiod;
            this.runsInSilo = runsInSilo;
            this.depmode = depmode;
            this.deps = deps;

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
        protected int randomseed;
        protected int count;
        protected DepMode depmode;
        protected IItemGrain[] deps;
        protected TimeSpan pollperiod;
        protected bool runsInSilo;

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

        private async Task<Dictionary<int, int>> ExecuteSequential()
        {
            var results = new Dictionary<int, int>();
            foreach (var item in deps)
                results.Merge(await item.Read());
            return results;
        }

        private async Task<Dictionary<int, int>> ExecuteParallel()
        {
            var tasks = new List<Task<Dictionary<int, int>>>();
            foreach (var item in deps)
                tasks.Add(item.Read());
            await Task.WhenAll(tasks);
            var results = new Dictionary<int, int>();
            foreach (var t in tasks)
                results.Merge(t.Result);
            return results;
        }

        public Task<Dictionary<int, int>> Execute()
        {
            switch (this.depmode)
            {
                case DepMode.Sequential:
                    return ExecuteSequential();
                case DepMode.Parallel:
                    return ExecuteParallel();
                default:
                    throw new Util.AssertionException("unhandled dependency mode");
            }

        }

    }
}
