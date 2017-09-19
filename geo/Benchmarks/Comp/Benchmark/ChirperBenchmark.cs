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
using Comp.Grains;
using GeoBenchmarks.Common.Templates;


#pragma warning disable 1998

namespace Comp.Benchmarks
{
    public class ChirperBenchmark : IBenchmark, ISupportsPowerQuery
    {

        public ChirperBenchmark()
        {
            scenarios = createscenarios();
        }

        // name of this benchmark
        public string Name { get { return "chirper"; } }

        private IScenario[] createscenarios()
        {
            return new IScenario[]
            {
            };
        }

        private IScenario[] scenarios;

        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {

            var parameters = JsonConvert.DeserializeObject<ChirperParameters>(jsonParameters);

            switch (parameters.clientname)
            {

#if OnReactiveBranch

                case "ClientReactive":
                    return new ChirperScenario<ChirperReactiveClient>(parameters, specification.configuration, coordinates);

                case "Reactive":
                    return new ChirperScenario<ChirperReactiveObserverClient>(parameters, specification.configuration, coordinates);

#endif
                case "Polling":
                    return new ChirperScenario<ChirperPollingClient>(parameters, configuration, coordinates);

                case "Pushing":
                    return new ChirperScenario<ChirperPushingClient>(parameters, configuration, coordinates);


                default:
                    throw new Exception("unknown client " + parameters.clientname);
            }
        }

        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {
            LoadRampTemplate.GeneratePowerQueryForResults(pq, Enum.GetNames(typeof(RateCategories)));
        }

    }


}
