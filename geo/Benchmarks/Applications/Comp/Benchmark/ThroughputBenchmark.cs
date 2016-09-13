using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Comp.Interfaces;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;


#pragma warning disable 1998

namespace Comp.Benchmarks
{
    public class ThroughputBenchmark : IBenchmark
    {
        private static int randomseedoffset = 0;

        private static int clients = 30;
        private static int items = 300;
        private static int deps = 4;
        private static int rounds = 100;
        private static int period = 500;
        private static int skip = 12;
        private static int chop = 10;


        public ThroughputBenchmark()
        {
            this.scenarios = createscenarios(false, DepMode.Sequential).Concat(
            createscenarios(false, DepMode.Parallel)).Concat(
            createscenarios(true, DepMode.Sequential)).Concat(
            createscenarios(true, DepMode.Parallel)).ToArray();
        }

        // name of this benchmark
        public string Name { get { return "compt"; } }

        // list of built-in scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] createscenarios(bool runClientsInSilo, DepMode depmode)
        {
            return new IScenario[]
            {
                // robots in clients - sequential
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 10, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 30, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 50, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 50, skip, chop, false)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Pushing", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Reactive", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Query", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "QueryReactive", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "QueryReactiveDisposed", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Mutation", clients, items, deps, rounds, period, DepMode.Sequential, true, randomseedoffset++, 0, skip, chop, false)),
            };
        }

        private IScenario[] scenarios;

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {

            var parameters = JsonConvert.DeserializeObject<ThroughputParameters>(json.ToString());

            switch (parameters.client)
            {
                case "Query":
                    return new ThroughputScenario<QueryClient>(parameters, seed);

#if OnReactiveBranch
                case "QueryReactive":
                    return new ThroughputScenario<QueryReactiveClient>(parameters, seed);

                case "QueryReactiveDisposed":
                    return new ThroughputScenario<QueryReactiveDisposedClient>(parameters, seed);

                case "Reactive":
                    return new ThroughputScenario<ReactiveClient>(parameters, seed);
#endif

                case "Mutation":
                    return new ThroughputScenario<MutationClient>(parameters, seed);


                case "Pushing":
                    return new ThroughputScenario<PushingClient>(parameters, seed);

                case "Polling":
                default:
                    return new ThroughputScenario<PollingClient>(parameters, seed);
            }


        }


        // parsing of http requests - not necessary, we do not separate lg from front end
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            throw new NotImplementedException();
        }

    }


}
