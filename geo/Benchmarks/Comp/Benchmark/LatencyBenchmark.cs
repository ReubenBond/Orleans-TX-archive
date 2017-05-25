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
    public class LatencyBenchmark : IBenchmark, ISupportsPowerQuery
    {
        
 
        // name of this benchmark
        public string Name { get { return "compl"; } }
 
        
        public IScenario CreateScenarioFromJson(string json)
        {

            var parameters = JsonConvert.DeserializeObject<TLatencyParameters>(json);

            switch (parameters.clientname) {
                case "Query":
                    return new LatencyScenario<QueryClient>(parameters);

#if OnReactiveBranch
                case "QueryReactive":
                    return new TLatencyScenario<QueryReactiveClient>(parameters);

                case "QueryReactiveDisposed":
                    return new TLatencyScenario<QueryReactiveDisposedClient>(parameters);

                case "Reactive":
                    return new TLatencyScenario<ReactiveClient>(parameters);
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

        public enum Metrics
        {
            propagation,
            mutation
        };


        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {

            var allfields = new List<string>();

            // add test context fields
            allfields.AddRange(new string[] { "testname", "scenarioname", "label", "id" });

            // add benchmark parameter fields
            allfields.AddRange(new string[] { "client", "items", "dep", "depmode", "runClientsInSilo", "trace" });

            // add template parameter fields
            allfields.AddRange(new string[] { "robots", "rate", "duration", "warmup", "cooldown" });

            // add other parameter fields
            allfields.AddRange(new string[] { "datacenters", "frontends" });

            // add the result fields
            allfields.AddRange(LatencyStatistics.Stats);

            var fieldlist = string.Join(", ", allfields.Select(f => $"\"{f}\""));

            pq.Transform("Expand Content", "Table.ExpandRecordColumn", $"\"Content\", {{{fieldlist}}}, {{{fieldlist}}}");

            // create separate rows for each metric
            LatencyStatistics.ExpandAllMetrics(pq);

        }

 
    }


}
