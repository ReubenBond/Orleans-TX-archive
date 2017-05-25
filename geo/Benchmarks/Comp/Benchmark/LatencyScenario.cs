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
    class LatencyScenario<Client> : FixedRateTemplate<LatencyScenario<Client>.State>, IScenario, IScenarioWithTracing where Client : IClient, new()
    {
        public TLatencyParameters parameters;

        // standard parameters for the fixed-rate template
        public override int NumRobots { get { return parameters.robots; } }
        public override double Rate { get { return parameters.rate; } }
        public override TimeSpan Duration { get { return TimeSpan.FromSeconds(parameters.duration); } }
        public override TimeSpan Warmup { get { return TimeSpan.FromSeconds(parameters.warmup); } }
        public override TimeSpan Cooldown { get { return TimeSpan.FromSeconds(parameters.cooldown); } }


        public LatencyScenario(TLatencyParameters parameters, int? seed = null)
        {
            this.parameters = parameters;
            parameters.InitRandomSeed();
        }

        public override string Name
        {
            get { return parameters.ToString(); }
        }
 
        public override string JsonParameters => JsonConvert.SerializeObject(parameters);

        
        public override IEnumerable<string> LatencyCategories { get { return Enum.GetNames(typeof(LatencyBenchmark.Metrics));  } }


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


        public class State 
        {

            public Random random;
 
            public IItemGrain[] deps;

            public IClient client;

        }
        
        public override async Task<State> RobotSetup(IRobotContext context)
        {
            var state = new State();

            state.random = new Random(context.RobotNumber ^ parameters.randomseed);
            state.deps = GetDependencies(parameters, state.random).ToArray();

            if (parameters.runClientsInSilo)
            {
                state.client = GrainClient.GrainFactory.GetGrain<IClient>((state.random.Next() + context.RobotNumber).ToString(), "Comp.Benchmarks." + parameters.clientname + "Client");
            }
            else
            {
                state.client = new Client();
            }

            var initresult = await state.client.Initialize(
                   context.RobotNumber,
                   parameters,
                   state.deps).WithTimeout(TimeSpan.FromSeconds(30), "init");

            context.Trace(string.Format("initialized result={0} deps={1}",
                string.Join(",", initresult.Select(p => string.Format("{0}:{1}", p.Key, p.Value))),
                string.Join(",", state.deps.Select(d => d.ToString()))));

           return state;
        }

         public override async Task RobotRequest(IRobotContext context, State state)
        {
            try
            {
                var randomitem = state.deps[state.random.Next(state.deps.Length)];

                if (parameters.trace.Contains("M"))
                    context.Trace(string.Format("mutating {0}: on {1}", context.RobotNumber, randomitem));

                var pair = await state.client.Mutate(randomitem).WithTimeout(TimeSpan.FromSeconds(25), "mutate");                

                context.RecordLatency(nameof(LatencyBenchmark.Metrics.mutation), (float)pair.Key.TotalMilliseconds);
                context.RecordLatency(nameof(LatencyBenchmark.Metrics.propagation), (float)pair.Value.TotalMilliseconds);
            }
            catch (Exception e)
            {
                context.Trace("Exception in request: " + e);
                throw e;
            }
        }

        public override async Task RobotCleanup(IRobotContext context, State state)
        {

            await state.client.Deactivate().WithTimeout(TimeSpan.FromSeconds(25), "deactivate");

        }


        public static List<IItemGrain> GetDependencies(BaseParameters parameters, Random random)
        {
            var deps = new List<IItemGrain>();
            for (int i = 0; i < parameters.deps; i++)
            {
                var depkey = random.Next(parameters.items);
                deps.Add(GrainClient.GrainFactory.GetGrain<IItemGrain>((parameters.randomseed + depkey).ToString()));
            }
            return deps;
        }


    }
}
