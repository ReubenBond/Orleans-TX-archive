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
        
        public ThroughputBenchmark()
        {
        }

        // name of this benchmark
        public string Name { get { return "compt"; } }

        // list of built-in scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }


        private IScenario[] scenarios = new IScenario[]
        {
            new ThroughputScenario<MutationClient>(new ThroughputParameters()  {
                    client = "Mutation",
                    robots = 2,
                    items = 10,
                    deps = 3,
                    depmode = DepMode.Sequential,
                    pollinterval = 0,
                    trace = false,
                    runClientsInSilo = true,
                    startclients = 10,
                    maxclients = 20,
                    stepclients = 1,
                    stepduration = 100,
                    clientticks = 10,
                    views = 10,
                    updateratio = 50,
                    throughputwindow = 1,
                }),
        };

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
