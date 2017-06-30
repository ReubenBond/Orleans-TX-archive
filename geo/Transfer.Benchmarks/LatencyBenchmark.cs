using GeoBenchmarks.Common;
using GeoBenchmarks.Common.Templates;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Benchmarks
{

    public class LatencyBenchmark : IBenchmark, ISupportsPowerQuery
    {


        // name of this benchmark
        public string Name { get { return "transfer-latency"; } }


        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {

            var parameters = JsonConvert.DeserializeObject<LatencyParameters>(jsonParameters);
            return new LatencyScenario(parameters, coordinates);
        }



        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {
            FixedRateTemplate.GeneratePowerQueryForResults(pq);
        }


    }


}


