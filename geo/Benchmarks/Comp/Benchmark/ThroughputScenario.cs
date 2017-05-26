using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using Orleans;
using Comp.Interfaces;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json.Converters;
using Comp.Benchmarks;
using GeoBenchmarks.Common.Templates;
using Orleans.Runtime;

namespace Comp.Benchmarks
{
    class ThroughputScenario<Client> : LoadRampTemplate<ThroughputScenario<Client>.State>
        where Client : IClient, new()
    {
        public ThroughputParameters parameters;

        // standard parameters for the fixed-rate template

        // starting load (= # of minirobots = # concurrent requests)
        public override int StartLoad { get { return parameters.startload; } }

        // time to go from zero to max load
        public override TimeSpan RampDuration { get { return TimeSpan.FromSeconds(parameters.rampduration); } }

        // maximum load (= # of minirobots = # concurrent requests)
        public override int MaxLoad { get { return parameters.maxload; } }

        // time to stay at max load
        public override TimeSpan HoldDuration { get { return TimeSpan.FromSeconds(parameters.holdduration); } }

        // granularity of steps
        public override TimeSpan Resolution { get { return TimeSpan.FromMilliseconds(parameters.resolution); } }

        // how many steps to include for smoothing throughput result
        public override TimeSpan ThroughputWindow { get { return TimeSpan.FromSeconds(parameters.throughputwindow); } }



        public ThroughputScenario(ThroughputParameters parameters, int? seed = null)
        {
            this.parameters = parameters;
            parameters.InitRandomSeed();
        }

        public override string Name
        {
            get { return parameters.ToString(); }
        }

        public override BaseParameters BaseParameters => parameters;


        public static List<IItemGrain> GetDependencies(CompParameters parameters, Random random)
        {
            var deps = new List<IItemGrain>();
            for (int i = 0; i < parameters.deps; i++)
            {
                var depkey = random.Next(parameters.items);
                deps.Add(GrainClient.GrainFactory.GetGrain<IItemGrain>((parameters.randomseed + depkey).ToString()));
            }
            return deps;
        }

        private List<Tuple<int, IClient, IItemGrain[]>> CreateLocalViewAndItemReferences(int number)
        {
            var views = new List<Tuple<int, IClient, IItemGrain[]>>();
            var random = new Random(number ^ parameters.randomseed);
            for (var i = 0; i < parameters.views; i++)
                if (i % NumRobots == number)
                {
                    var deps = GetDependencies(parameters, random).ToArray();
                    var item = deps[random.Next(deps.Length)];
                    var key = parameters.randomseed + "#" + i.ToString();
                    var client = GrainClient.GrainFactory.GetGrain<IClient>(key, "Comp.Benchmarks." + parameters.clientname + "Client");
                    views.Add(new Tuple<int, IClient, IItemGrain[]>(i, client, deps));
                }
            return views;
        }


        public class State
        {
            public IRobotContext context;
            public Random random;
            public List<Tuple<int, IClient, IItemGrain[]>> views;
        }


        public override Task<State> InitializeRobot(IRobotContext context)
        {
            var state = new State()
            {
                context = context,
                random = new Random(context.RobotNumber ^ parameters.randomseed),
                views = CreateLocalViewAndItemReferences(context.RobotNumber),
            };

            var asyncpipeline = new AsyncPipeline(10);

            foreach (var tuple in state.views)
            {
                context.Trace("creating view " + tuple.Item2);

                asyncpipeline.Add(tuple.Item2.Initialize(
                   tuple.Item1,
                   parameters,
                   tuple.Item3));
            }

            asyncpipeline.Wait(); // ok to block here... single robot per load generator

            return Task.FromResult(state);
        }

     

        public override void StartMiniRobot(IMiniRobotContext context)
        {
            var viewid = context.MiniRobotNumber % context.RobotState.views.Count;
            var viewtuple = context.RobotState.views[viewid];
            var view = viewtuple.Item2;
            var deps = viewtuple.Item3;

            // Start a mini-robot that generates reads/updates
            new MiniRobot(context, view, deps, parameters, 1500);
        }

        public override Task CleanupRobot(State state)
        {
            var asyncpipeline = new AsyncPipeline(10);

            foreach (var tuple in state.views)
            {
                state.context.Trace("deactivating view " + tuple.Item2);

                asyncpipeline.Add(tuple.Item2.Deactivate());

            }
            asyncpipeline.Wait(); // ok to block here... single robot per load generator

            return TaskDone.Done;
        }


        public class MiniRobot
        {
            IMiniRobotContext context;
            Stopwatch stopwatch;
            int maxduration;
            int robot;
            int number;
            IClient view;
            IItemGrain[] items;
            ThroughputParameters parameters;
            Random random;
            int seqno;
            IMiniRobotContext tracer;

            public Task Task { get; private set; }


            public MiniRobot(IMiniRobotContext context, IClient view, IItemGrain[] items, ThroughputParameters parameters, int maxduration)
            {
                this.items = items;
                this.view = view;
                this.parameters = parameters;
                this.robot = context.RobotState.context.RobotNumber;
                this.number = context.MiniRobotNumber;

                this.random = new Random(number ^ parameters.randomseed);
                this.stopwatch = new Stopwatch();
                this.maxduration = maxduration;
                this.context = context;

                this.Task = Task.Factory.StartNew(() => Start());

                if (parameters.trace.Contains("M"))
                    tracer = context;

            }

            private async Task Start()
            {
                tracer?.Trace($"Start view={view}");

                var stopwatch = new Stopwatch();

                while (!context.CancellationToken.IsCancellationRequested)
                {
                    stopwatch.Restart();
                    TimeSpan time;
                    try
                    {
                        var r = random.NextDouble() * 100;

                        // update
                        if (r < parameters.updateratio)
                        {
                            var item = items[random.Next(items.Length)];
                            tracer?.Trace($"Update {item}");
                            var task = item.Update(number, ++seqno);
                            context.RecordStarted();
                            await task.WithCancellation(context.CancellationToken).ConfigureAwait(false);

                            // read
                        }
                        else
                        {
                            tracer?.Trace($"Read {view}");
                            var task = view.Read();
                            context.RecordStarted();
                            await task.WithCancellation(context.CancellationToken).ConfigureAwait(false);
                        }


                        time = stopwatch.Elapsed;
                        stopwatch.Stop();


                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < maxduration)
                        {
                            context.RecordFinished();
                        }

                        // throw away requests that took too long
                        else
                        {
                            context.RecordFailed();
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        tracer?.Trace($"Canceled");
                        break;
                    }
                    catch (Exception e)
                    {
                        tracer?.Trace($"Exception {e}");
                        context.RecordFailed();
                        stopwatch.Stop();
                    }
                }

            }
        }


    }
}