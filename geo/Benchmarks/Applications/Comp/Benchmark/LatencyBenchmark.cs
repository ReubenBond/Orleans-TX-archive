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
 
        
        public IScenario CreateScenarioFromJson(string json)
        {

            var parameters = JsonConvert.DeserializeObject<LatencyParameters>(json);

            switch (parameters.clientname) {
                case "Query":
                    return new LatencyScenario<QueryClient>(parameters);

#if OnReactiveBranch
                case "QueryReactive":
                    return new LatencyScenario<QueryReactiveClient>(parameters);

                case "QueryReactiveDisposed":
                    return new LatencyScenario<QueryReactiveDisposedClient>(parameters);

                case "Reactive":
                    return new LatencyScenario<ReactiveClient>(parameters);
#endif

                case "Mutation":
                    return new LatencyScenario<MutationClient>(parameters);

                case "Pushing":
                    return new LatencyScenario<PushingClient>(parameters);

                case "Polling":
                default:
                    return new LatencyScenario<PollingClient>(parameters);
            }

            
        }

 
    }


}
