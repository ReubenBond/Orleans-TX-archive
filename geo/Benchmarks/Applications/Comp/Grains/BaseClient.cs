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
            this.tags = result;

            return result;
        }

        public Task<Dictionary<int, int>> Read()
        {
            return Task.FromResult(tags); 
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
            reqfailed = 0;
            var tasktask = Task.Factory.StartNew(async () =>
            {
                while (!ctokensource.IsCancellationRequested)
                {
                    // mutate a random item from the dependencies and time it
                    var item = deps[random.Next(deps.Length)];
                    stopwatch.Restart();
                    try
                    {
                        var task = item.Update(clientnumber, count).ConfigureAwait(false);
                        Interlocked.Increment(ref reqstarted);
                        await task;
                        var time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // throw away requests that took longer than the size of the sliding window
                        if (time.TotalMilliseconds < (tparameters.throughputwindow * tparameters.stepduration))
                        {
                            Interlocked.Increment(ref reqfinished);
                        }
                        else
                        {
                            Interlocked.Increment(ref reqfailed);
                        }
                    }
                    catch (Exception e)
                    {
                        Interlocked.Increment(ref reqfailed);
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
        protected Dictionary<int, int> tags = new Dictionary<int, int>();

        Random random;

        protected volatile int reqfinished;
        protected volatile int reqstarted;
        protected volatile int reqfailed;

        protected CancellationTokenSource ctokensource = new CancellationTokenSource();
        protected TaskCompletionSource<Exception> completed = new TaskCompletionSource<Exception>();

        protected System.Timers.Timer timer;

        protected TaskCompletionSource<TimeSpan> promise;
        protected Stopwatch stopwatch;

        public int Count { get { return count; } }

        public Task<int> GetReqFinished() {
            return Task.FromResult(reqfinished);
        }
        public Task<int> GetReqStarted() {
            return Task.FromResult(reqstarted);
        }
        public Task<int> GetReqFailed() {
            return Task.FromResult(reqfailed);
        }


        public void HandleResult(Dictionary<int, int> result)
        {
            int c;
            if (promise != null && result.TryGetValue(clientnumber, out c) && c >= count)
            {
                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }
        }


        public virtual Task ShutDown(bool isgrain)
        {
            ctokensource.Cancel();
            if (timer != null)
            {
                timer.Dispose();
            }

            if (isgrain)
                this.DeactivateOnIdle();

            return TaskDone.Done;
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
