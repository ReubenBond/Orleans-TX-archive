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
    public class ThroughputBenchmark : IBenchmark, ISupportsPowerQuery
    {
        public ThroughputBenchmark()
        {
        }

        // name of this benchmark
        public string Name { get { return "compt"; } }


        public IScenario CreateScenarioFromJson(string json)
        {

            var parameters = JsonConvert.DeserializeObject<ThroughputParameters>(json);

            switch (parameters.clientname)
            {

#if OnReactiveBranch
                case "QueryReactive":
                    return new ThroughputScenario<QueryReactiveClient>(parameters, seed);
#endif

                case "Mutation":
                    return new ThroughputScenario<MutationClient>(parameters);


                case "Pushing":
                    return new ThroughputScenario<PushingClient>(parameters);

                case "Polling":
                    return new ThroughputScenario<PollingClient>(parameters);

                default:
                    throw new ArgumentException("invalid client type for throughput scenario");
            }


        }

        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {

            var allfields = new List<string>();

            // add test context fields
            allfields.AddRange(new string[] { "testname", "scenarioname", "label", "id" });

            // add benchmark parameter fields
            allfields.AddRange(new string[] { "client", "items", "dep", "depmode", "runClientsInSilo", "trace" });
            allfields.AddRange(new string[] { "views", "updateratio" });

            // add template parameter fields
            allfields.AddRange(new string[] { "startload", "maxload", "rampduration", "holdduration", "resolution", "throughputwindow" });

            // add other parameter fields
            allfields.AddRange(new string[] { "datacenters", "frontends" });

            LoadRampTemplate.GeneratePowerQueryForResults(pq, allfields);
        }




    }


}
