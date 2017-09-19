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


        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {

            var parameters = JsonConvert.DeserializeObject<ThroughputParameters>(jsonParameters);

            switch (parameters.clientname)
            {

#if OnReactiveBranch
                case "QueryReactive":
                    return new ThroughputScenario<QueryReactiveClient>(parameters, specification.configuration, coordinates);
#endif

                case "Mutation":
                    return new ThroughputScenario<MutationClient>(parameters, configuration, coordinates);


                case "Pushing":
                    return new ThroughputScenario<PushingClient>(parameters, configuration, coordinates);

                case "Polling":
                    return new ThroughputScenario<PollingClient>(parameters, configuration, coordinates);

                default:
                    throw new ArgumentException("invalid client type for throughput scenario");
            }


        }

        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {
            LoadRampTemplate.GeneratePowerQueryForResults(pq, Enum.GetNames(typeof(RateCategories)));
        }




    }


}
