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
    public class ChirperBenchmark : IBenchmark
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

        public IScenario CreateScenarioFromJson(string json)
        {

            var parameters = JsonConvert.DeserializeObject<ChirperParameters>(json);

            switch (parameters.clientname)
            {

#if OnReactiveBranch

                case "ClientReactive":
                    return new ChirperScenario<ChirperReactiveClient>(parameters, seed);

                case "Reactive":
                    return new ChirperScenario<ChirperReactiveObserverClient>(parameters, seed);

#endif
                case "Polling":
                    return new ChirperScenario<ChirperPollingClient>(parameters);

                case "Pushing":
                    return new ChirperScenario<ChirperPushingClient>(parameters);


                default:
                    throw new Exception("unknown client " + parameters.clientname);
            }
        }

        public void GeneratePowerQuery(PowerQueryBuilder pq)
        {

            var allfields = new List<string>();

            // add test context fields
            allfields.AddRange(new string[] { "testname", "scenarioname", "label", "id" });

            // add benchmark parameter fields
            allfields.AddRange(new string[] { "client", "items", "dep", "depmode", "runClientsInSilo", "trace" });
            allfields.AddRange(new string[] { "bias" });

            // add template parameter fields
            allfields.AddRange(new string[] { "startload", "maxload", "rampduration", "holdduration", "resolution", "throughputwindow" });

            // add other parameter fields
            allfields.AddRange(new string[] { "datacenters", "frontends" });

            LoadRampTemplate.GeneratePowerQueryForResults(pq, allfields);
        }

    }


}
