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
using Orleans.Runtime;
using GeoBenchmarks.Common.Templates;

namespace Comp.Benchmarks
{
    class LatencyScenario<Client> : FixedRateTemplate, IScenarioWithTracing, IScenarioWithDescriptiveName
        where Client : IClient, new()
    {
        public LatencyParameters parameters;

        // standard parameters for the fixed-rate template
        public override int NumRobots { get { return parameters.robots; } }
        public override double Rate { get { return parameters.rate; } }
        public override TimeSpan Duration { get { return TimeSpan.FromSeconds(parameters.duration); } }
        public override TimeSpan Warmup { get { return TimeSpan.FromSeconds(parameters.warmup); } }
        public override TimeSpan Cooldown { get { return TimeSpan.FromSeconds(parameters.cooldown); } }


        public LatencyScenario(LatencyParameters parameters, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            parameters.InitRandomSeed(coordinates);
        }

        public string Name
        {
            get { return parameters.ToString(); }
        }
         
        public override IEnumerable<string> LatencyMetrics { get { return Enum.GetNames(typeof(LatencyBenchmark.Metrics));  } }


        // use relatively short timeouts for all of these
        public override TimeSpan SetupTimeout { get { return TimeSpan.FromMinutes(1); } }
        public override TimeSpan RunTimeout { get { return Duration + TimeSpan.FromMinutes(1); } }
        public override TimeSpan RequestTimeout { get { return TimeSpan.FromMinutes(1); } }
        public override TimeSpan CleanupTimeout { get { return TimeSpan.FromMinutes(1); } }


        public IEnumerable<KeyValuePair<string, Severity>> GetLogLevels()
        {
            if (parameters.trace.Contains("3"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose3);
            }
            else if (parameters.trace.Contains("2"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose2);
            }
            else if (parameters.trace.Contains("1"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose);
            }
        }

        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot()
            {
                context = context,
                random = new Random(),
                parameters = parameters
            };

            await robot.Setup();

            return robot;
        }


        public class Robot : IRobot
        {
            public IRobotContext context;
            public Random random;
            public LatencyParameters parameters;

            public List<IItemGrain> deps;
            public IClient client;

            public async Task Setup()
            { 
                // compute dependencies
                deps = new List<IItemGrain>();
                for (int i = 0; i < parameters.deps; i++)
                {
                    var depkey = random.Next(parameters.items);
                    deps.Add(GrainClient.GrainFactory.GetGrain<IItemGrain>((parameters.randomseed + depkey).ToString()));
                }

                // create client
                if (parameters.runClientsInSilo)
                {
                    client = GrainClient.GrainFactory.GetGrain<IClient>((random.Next() + context.RobotNumber).ToString(), "Comp.Benchmarks." + parameters.clientname + "Client");
                }
                else
                {
                    client = new Client();
                }

                // initialize client
                var initresult = await client.Initialize(
                       context.RobotNumber,
                       parameters,
                       deps.ToArray()).WithTimeout(TimeSpan.FromSeconds(30), "init");

                context.Trace(string.Format("initialized result={0} deps={1}",
                    string.Join(",", initresult.Select(p => string.Format("{0}:{1}", p.Key, p.Value))),
                    string.Join(",", deps.Select(d => d.ToString()))));
            }

            public async Task IssueRequest()
            {
                try
                {
                    var randomitem = deps[random.Next(deps.Count)];

                    if (parameters.trace.Contains("M"))
                        context.Trace(string.Format("mutating {0}: on {1}", context.RobotNumber, randomitem));

                    var pair = await client.Mutate(randomitem).WithTimeout(TimeSpan.FromSeconds(25), "mutate");

                   context.RecordLatency(nameof(LatencyBenchmark.Metrics.mutation), (float)pair.Key.TotalMilliseconds);
                   context.RecordLatency(nameof(LatencyBenchmark.Metrics.propagation), (float)pair.Value.TotalMilliseconds);
                }
                catch (Exception e)
                {
                    context.Trace("Exception in request: " + e);
                    throw e;
                }
            }

            public async Task<string> Cleanup()
            {
                await client.Deactivate().WithTimeout(TimeSpan.FromSeconds(25), "deactivate");
                return "ok";
            }

          }
    }
}
