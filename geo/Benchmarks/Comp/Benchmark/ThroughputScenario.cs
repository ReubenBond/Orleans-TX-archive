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
    class ThroughputScenario<Client> : LoadRampTemplate, IScenarioWithDescriptiveName
        where Client : IClient, new()
    {
        public ThroughputParameters parameters;

        private TestConfiguration configuration;

        // standard parameters for the fixed-rate template

        // starting load (= # of minirobots = # concurrent requests)
        public override int StartLoad => parameters.startload;

        // time to go from zero to max load
        public override TimeSpan RampDuration => TimeSpan.FromSeconds(parameters.rampduration); 

        // maximum load (= # of minirobots = # concurrent requests)
        public override int MaxLoad => parameters.maxload; 

        // time to stay at max load
        public override TimeSpan HoldDuration => TimeSpan.FromSeconds(parameters.holdduration); 

        // granularity of steps
        public override int Resolution => parameters.resolution; 

        // how many steps to include for smoothing throughput result
        public override TimeSpan ThroughputWindow => TimeSpan.FromSeconds(parameters.throughputwindow);

        public override TimeSpan RequestLoopShutdownTimeout => TimeSpan.FromMinutes(3);

        public ThroughputScenario(ThroughputParameters parameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.InitRandomSeed(coordinates);
        }

        public string Name => parameters.ToString(); 

        public override TestConfiguration Configuration => configuration;

        public override IEnumerable<string> RateMetrics => Enum.GetNames(typeof(RateCategories));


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


        public class Robot : IRobot
        {
            public IRobotContext context;
            public Random random;
            public List<Tuple<int, IClient, IItemGrain[]>> views;
            public ThroughputParameters parameters;

            public Task StartNewRequestLoop(IRequestLoopContext context)
            {
                var viewid = context.RequestLoopNumber % views.Count;
                var viewtuple = views[viewid];
                var view = viewtuple.Item2;
                var deps = viewtuple.Item3;

                // Start a mini-robot that generates reads/updates
                var minirobot = new MiniRobot(this, context, view, deps, parameters, 1500);
                return minirobot.Task;
            }

            public Task Cleanup()
            {
                var asyncpipeline = new AsyncPipeline(10);

                foreach (var tuple in views)
                {
                    context.Trace("deactivating view " + tuple.Item2);

                    asyncpipeline.Add(tuple.Item2.Deactivate());

                }
                asyncpipeline.Wait(); // ok to block here... single robot per load generator

                return Task.CompletedTask;
            }

        }


        public override Task<IRobot> InitializeRobot(IRobotContext context)
        {
            var robot = new Robot()
            {
                context = context,
                random = new Random(context.RobotNumber ^ parameters.randomseed),
                views = CreateLocalViewAndItemReferences(context.RobotNumber),
                parameters = parameters
            };

            var asyncpipeline = new AsyncPipeline(10);

            foreach (var tuple in robot.views)
            {
                context.Trace("creating view " + tuple.Item2);

                asyncpipeline.Add(tuple.Item2.Initialize(
                   tuple.Item1,
                   parameters,
                   tuple.Item3));
            }

            asyncpipeline.Wait(); // ok to block here... single robot per load generator

            return Task.FromResult((IRobot) robot);
        }

        public class MiniRobot
        {
            Robot robot;
            IRequestLoopContext context;
            Stopwatch stopwatch;
            int maxduration;
            int number;
            IClient view;
            IItemGrain[] items;
            ThroughputParameters parameters;
            Random random;
            int seqno;
            IRequestLoopContext tracer;

            public Task Task { get; private set; }


            public MiniRobot(Robot robot, IRequestLoopContext context, IClient view, IItemGrain[] items, ThroughputParameters parameters, int maxduration)
            {
                this.robot = robot;
                this.items = items;
                this.view = view;
                this.parameters = parameters;
                this.number = context.RequestLoopNumber;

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
                            context.Record(nameof(RateCategories.started));
                            await task.WithCancellation(context.CancellationToken).ConfigureAwait(false);

                            // read
                        }
                        else
                        {
                            tracer?.Trace($"Read {view}");
                            var task = view.Read();
                            context.Record(nameof(RateCategories.started));
                            await task.WithCancellation(context.CancellationToken).ConfigureAwait(false);
                        }


                        time = stopwatch.Elapsed;
                        stopwatch.Stop();


                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < maxduration)
                        {
                            context.Record(nameof(RateCategories.finished));
                        }

                        // throw away requests that took too long
                        else
                        {
                            context.Record(nameof(RateCategories.failed));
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
                        context.Record(nameof(RateCategories.failed));
                        stopwatch.Stop();
                    }
                }

            }
        }


    }
}