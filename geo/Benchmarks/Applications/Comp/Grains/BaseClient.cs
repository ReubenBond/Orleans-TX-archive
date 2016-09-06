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
            BaseParameters parameters,
            LatencyParameters lparameters,
            ThroughputParameters tparameters,
            IItemGrain[] deps)
        {
            this.clientnumber = clientnumber;
            this.deps = deps;
            this.parameters = parameters;
            this.lparameters = lparameters;
            this.tparameters = tparameters;
            this.random = new Random(parameters.randomseed + parameters.randomseedoffset);
            this.stopwatch = new Stopwatch();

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


        public Task ContinuousMutation()
        {
            //var ctokensource = new CancellationTokenSource();
            //var completed = new TaskCompletionSource<List<int>>();
            reqfinished = 0;
            reqstarted = 0;
            var tasktask = Task.Factory.StartNew(async () =>
            {
                while (!ctokensource.IsCancellationRequested)
                {
                    try
                    {
                        // mutate a random item from the dependencies and time it
                        var item = deps[random.Next(deps.Length)];

                        stopwatch.Restart();
                        var task = item.Update(clientnumber, count).ConfigureAwait(false);
                        reqstarted++;
                        await task;
                        var time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // throw away requests that took longer than 2000ms
                        if (time.TotalMilliseconds < 2000)
                        {
                            reqfinished++;
                        }
                    }
                    catch (System.OperationCanceledException e)
                    {
                        stopwatch.Stop();
                        Trace.TraceWarning("mutation timed out");
                    }
                }
            });

            return tasktask;
        }

        // number and count are used to tag item updates
        protected int clientnumber;
        protected int count;
        protected IItemGrain[] deps;
        protected ThroughputParameters tparameters;
        protected LatencyParameters lparameters;
        protected BaseParameters parameters;
        Random random;

        public int reqfinished { get; private set; }
        public int reqstarted { get; private set; }

        protected CancellationTokenSource ctokensource = new CancellationTokenSource();
        protected TaskCompletionSource<Exception> completed = new TaskCompletionSource<Exception>();

        protected System.Timers.Timer timer;

        protected TaskCompletionSource<TimeSpan> promise;
        protected Stopwatch stopwatch;

        public int Count { get { return count; } }

        public Task<int> GetReqFinished() { return Task.FromResult(reqfinished); }
        public Task<int> GetReqStarted() { return Task.FromResult(reqstarted); }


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
            if (timer != null)
            {
                timer.Dispose();
            }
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
            switch (this.parameters.depmode)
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
