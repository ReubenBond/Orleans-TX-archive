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
#if OnReactiveBranch
            // standing reactive query
            CreateScenarioForLocalDebugging<QueryReactiveDisposedClient>(),
#endif
            // no propaagation at all - serves as baseline as it creates no overhead
            CreateScenarioForLocalDebugging<MutationClient>(),

            // manual pushing
            CreateScenarioForLocalDebugging<PushingClient>(),

            // polling
            CreateScenarioForLocalDebugging<PollingClient>(),
        };


        private static AltThroughputScenario<C> CreateScenarioForLocalDebugging<C>() where C : IClient, new()
        {
            return new AltThroughputScenario<C>(new ThroughputParameters()
            {
                client = "Mutation",
                robots = 2,
                items = 10,
                deps = 3,
                depmode = DepMode.Parallel,
                pollinterval = 300,
                trace = true,
                runClientsInSilo = true,
                startclients = 10,
                maxclients = 20,
                stepclients = 2,
                stepduration = 100,
                clientticks = 5,
                views = 10,
                updateratio = 50,
                throughputwindow = 3,
            });
        }

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {

            var parameters = JsonConvert.DeserializeObject<ThroughputParameters>(json.ToString());

            switch (parameters.client)
            {

#if OnReactiveBranch
                case "QueryReactiveDisposed":
                    return new AltThroughputScenario<QueryReactiveDisposedClient>(parameters, seed);
#endif

                case "Mutation":
                    return new AltThroughputScenario<MutationClient>(parameters, seed);


                case "Pushing":
                    return new AltThroughputScenario<PushingClient>(parameters, seed);

                case "Polling":
                    return new AltThroughputScenario<PollingClient>(parameters, seed);

                default:
                    throw new ArgumentException("invalid client type for throughput scenario");
            }


        }


        // parsing of http requests - not necessary, we do not separate lg from front end
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            throw new NotImplementedException();
        }

    }


}
