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
        // name of this benchmark
        public string Name { get { return "compl"; } }

        // list of built-in scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] scenarios = new IScenario[]
        {
             new LatencyScenario<PollingClient>(new LatencyParameters()
             {
                 label = "dbg",
                 client = "Polling",
                 clients = 5,
                 items = 5,
                 deps = 3,
                 depmode = DepMode.Sequential,
                 rounds = 20,
                 period = 500, 
                 skip = 3,
                 randomseedoffset = 1,
                 trace = true
             }),
             new LatencyScenario<PollingClient>(new LatencyParameters()
             {
                 label = "dbg",
                 client = "Polling",
                 clients = 5,
                 items = 5,
                 deps = 3,
                 depmode = DepMode.Parallel,
                 rounds = 20,
                 period = 500,
                 skip = 3,
                 randomseedoffset = 2,
                 trace = true
             }),
             new LatencyScenario<ReactiveClient>(new LatencyParameters()
             {
                 label = "debg-Reactive",
                 client = "Reactive",
                 clients = 5,
                 items = 5,
                 deps = 3,
                 depmode = DepMode.Parallel,
                 rounds = 20,
                 period = 500,
                 skip = 3,
                 randomseedoffset = 2,
                 trace = true
             })

        };

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {

            var parameters = JsonConvert.DeserializeObject<LatencyParameters>(json.ToString());

            switch (parameters.client) {
                case "Query":
                    return new LatencyScenario<QueryClient>(parameters, seed);

                case "QueryReactive":
                    return new LatencyScenario<QueryReactiveClient>(parameters, seed);

                case "QueryReactiveDisposed":
                    return new LatencyScenario<QueryReactiveDisposedClient>(parameters, seed);


                case "Mutation":
                    return new LatencyScenario<MutationClient>(parameters, seed);


                case "Reactive":
                    return new LatencyScenario<ReactiveClient>(parameters, seed);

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
