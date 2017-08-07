using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using Orleans.Runtime;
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
    /// Superclass for all implementations of the client.
    /// </summary>
    [Serializable]
    public abstract class BaseClient : Grain, IClient
    {
        // set up / clean up specific mechanisms in derived classes
        protected abstract Task Initialize();
        protected abstract Task ShutDown();

        // number and count are used to tag item updates
        protected int viewnumber;
        protected int count;
        protected IItemGrain[] deps;
        protected CompParameters parameters;
        protected Dictionary<int, int> tags = new Dictionary<int, int>();


        protected TaskCompletionSource<TimeSpan> promise;
        protected Stopwatch stopwatch;



        public async Task<Dictionary<int, int>> Initialize(
            int viewnumber,
            CompParameters parameters,
            IItemGrain[] deps)
        {

            if (this.deps != null)
                Fail("Double Initialization");

            this.viewnumber = viewnumber;
            this.deps = deps;
            this.parameters = parameters;
            this.stopwatch = new Stopwatch();
            this.enableLogging = parameters.trace.Contains("V");

            await Subscribe().WithTimeout(TimeSpan.FromSeconds(25), "subscribe items");

            await Initialize().WithTimeout(TimeSpan.FromSeconds(25), "initialize client");

            if (tags.ContainsKey(viewnumber))
                Fail($"all item grains must be fresh at beginning {Computation.FormatTags(tags)}");

            Log("Initialized");

            return tags;
        }

        public async Task Deactivate()
        {
            if (deps == null)
                Fail("Double Deactivation");

            await UnSubscribe().WithTimeout(TimeSpan.FromSeconds(25), "unsubscribe items");

            await ShutDown().WithTimeout(TimeSpan.FromSeconds(25), "shutdown client");

            if (parameters.runClientsInSilo)
                DeactivateOnIdle();

            deps = null;

            Log("Shut down");
        }


        public override Task OnDeactivateAsync()
        {
            Log("Deactivated");
            return Task.CompletedTask;
        }


        public override Task OnActivateAsync()
        {
            location = this.AsReference<IClient>().ToString();
            grainlogger = GetLogger();
            return Task.CompletedTask;
        }
        private bool enableLogging;
        private string location;
        private Logger grainlogger;

        protected void Log(string format, params object[] args)
        {
            if (enableLogging)
                (grainlogger ?? GrainClient.Logger).Info($"V{viewnumber:D6} {location ?? "client"} {format}", args);
        }
        public void Fail(string msg)
        {
            (grainlogger ?? GrainClient.Logger).Error(66, $"V{viewnumber:D6} {location ?? "client"} Failure {msg}");
            throw new Util.AssertionException(msg);
        }

        public Task<Dictionary<int, int>> Read()
        {
            return Task.FromResult(tags);
        }

        public static TimeSpan PropagationTimeLimit = TimeSpan.FromSeconds(20);

        public virtual async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            promise = new TaskCompletionSource<TimeSpan>();

            stopwatch.Restart();

            Log("await mutation {0} {1}", count, item);

            await item.Update(viewnumber, count); ;

            Log("await propagation");

            var time1 = stopwatch.Elapsed;
            TimeSpan time2;

            //try
            //{

            time2 = await promise.Task.WithTimeout(TimeSpan.FromSeconds(20), "await propagation");

            Log("received both");

            //}
            //catch (System.TimeoutException)
            //{
            //    time2 = TimeSpan.Zero; // marks error
            //}

            stopwatch.Stop();

            return new KeyValuePair<TimeSpan, TimeSpan>(time1, time2);
        }

        public void HandleResult(Dictionary<int, int> result)
        {
            int c;
            Computation.Merge(this.tags, result);

            if (promise != null && result.TryGetValue(viewnumber, out c) && c >= count)
            {
                Log("received result {0}", c);

                // we have received our own tag
                promise.TrySetResult(stopwatch.Elapsed);
            }
            else
            {
                Log("received irrelevant result {0}", result.ContainsKey(viewnumber) ? result[viewnumber] : 0);
            }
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
                    Fail("unhandled dependency mode");
                    return null;
            }
        }



        // set up connections with items (used for refcounted deactivation, and for pushing in push client 
        protected async virtual Task Subscribe()
        {
            var tasks = deps.Select((item) => item.Subscribe()).ToList();
            await Task.WhenAll(tasks);
        }

        protected async virtual Task UnSubscribe()
        {
            var tasks = deps.Select((item) => item.UnSubscribe()).ToList();
            await Task.WhenAll(tasks);
        }



    }
}
