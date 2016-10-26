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
    public class LatencyBenchmark : IBenchmark
    {
        private static int randomseedoffset = 0;

        //private static int robots = 30;
        //private static int items = 300;
        //private static int deps = 4;
        //private static int rounds = 100;
        //private static int period = 500;
        //private static int skip = 12;
        //private static int chop = 10;
        //private static bool trace = true;


        // settings for debugging locally
        private static int robots = 6;
        private static int items = 2;
        private static int deps = 2;
        private static int rounds = 4;
        private static int period = 300;
        private static int skip = 1;
        private static int chop = 1;
        private static bool trace = false;
        private static bool tracereactive = false;

        public LatencyBenchmark()
        {
            this.scenarios = createscenarios(false, DepMode.Sequential).Concat(
            createscenarios(false, DepMode.Parallel)).Concat(
            createscenarios(true, DepMode.Sequential)).Concat(
            createscenarios(true, DepMode.Parallel)).ToArray();

        }

        // name of this benchmark
        public string Name { get { return "compl"; } }

        // list of built-in scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] createscenarios(bool runClientsInSilo, DepMode depmode)
        {
            return new IScenario[]
            {
                // robots in clients - sequential
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 10, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 30, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 50, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Polling", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 50, skip, chop, trace, tracereactive)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Pushing", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Reactive", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Query", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "QueryReactive", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),
                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "QueryReactiveDisposed", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),

                new LatencyScenario<PollingClient>(new LatencyParameters("latency", "Mutation", robots, items, deps, rounds, period, depmode, runClientsInSilo, randomseedoffset++, 0, skip, chop, trace, tracereactive)),
            };
        }

        private IScenario[] scenarios;

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {

            var parameters = JsonConvert.DeserializeObject<LatencyParameters>(json.ToString());

            switch (parameters.client) {
                case "Query":
                    return new LatencyScenario<QueryClient>(parameters, seed);

#if OnReactiveBranch
                case "QueryReactive":
                    return new LatencyScenario<QueryReactiveClient>(parameters, seed);

                case "QueryReactiveDisposed":
                    return new LatencyScenario<QueryReactiveDisposedClient>(parameters, seed);

                case "Reactive":
                    return new LatencyScenario<ReactiveClient>(parameters, seed);
#endif

                case "Mutation":
                    return new LatencyScenario<MutationClient>(parameters, seed);

                case "Pushing":
                    return new LatencyScenario<PushingClient>(parameters, seed);

                case "Polling":
                default:
                    return new LatencyScenario<PollingClient>(parameters, seed);
            }

            
        }


        // parsing of http requests - not necessary, we do not separate lg from front end
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            throw new NotImplementedException();
        }

    }


}
