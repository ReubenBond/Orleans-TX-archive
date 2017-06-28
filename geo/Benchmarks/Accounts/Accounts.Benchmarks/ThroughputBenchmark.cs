using GeoBenchmarks.Common;
using GeoBenchmarks.Common.Templates;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Accounts.Benchmarks
{

    public class ThroughputBenchmark : IBenchmark, ISupportsPowerQuery
    {


        // name of this benchmark
        public string Name { get { return "acct"; } }


        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {

            var parameters = JsonConvert.DeserializeObject<ThroughputParameters>(jsonParameters);
            return new ThroughputScenario(parameters, configuration, coordinates);
        }


        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {
            LoadRampTemplate.GeneratePowerQueryForResults(pq);
        }


    }


}


