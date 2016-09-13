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


#pragma warning disable 1998

namespace Comp.Benchmarks
{
    public class ChirperBenchmar : IBenchmark
    {

        public ChirperBenchmar()
        {
            scenarios = createscenarios();
        }

        // name of this benchmark
        public string Name { get { return "compt"; } }

        // list of built-in scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] createscenarios()
        {
            return new IScenario[]
            {
            };
        }

        private IScenario[] scenarios;

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {

            var parameters = JsonConvert.DeserializeObject<ChirperParameters>(json.ToString());


            return new ChirperScenario<ChirperGrainPolling>(parameters, seed);
        }


        // parsing of http requests - not necessary, we do not separate lg from front end
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            throw new NotImplementedException();
        }

    }


}
