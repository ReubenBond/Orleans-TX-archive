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
using GeoBenchmarks.Common.Templates;


#pragma warning disable 1998

namespace Comp.Benchmarks
{
    public class LatencyBenchmark : IBenchmark, ISupportsPowerQuery
    {
        
 
        // name of this benchmark
        public string Name { get { return "compl"; } }
 
        
        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {

            var parameters = JsonConvert.DeserializeObject<LatencyParameters>(jsonParameters);

            switch (parameters.clientname) {
                case "Query":
                    return new LatencyScenario<QueryClient>(parameters, coordinates);

#if OnReactiveBranch
                case "QueryReactive":
                    return new TLatencyScenario<QueryReactiveClient>(parameters, coordinates);

                case "QueryReactiveDisposed":
                    return new TLatencyScenario<QueryReactiveDisposedClient>(parameters, coordinates);

                case "Reactive":
                    return new TLatencyScenario<ReactiveClient>(parameters, coordinates);
#endif

                case "Mutation":
                    return new LatencyScenario<MutationClient>(parameters, coordinates);

                case "Pushing":
                    return new LatencyScenario<PushingClient>(parameters, coordinates);

                case "Polling":
                default:
                    return new LatencyScenario<PollingClient>(parameters, coordinates);
            }

            
        }

        public enum Metrics
        {
            propagation,
            mutation
        };


        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {
            FixedRateTemplate.GeneratePowerQueryForResults(pq);
        }

 
    }


}
