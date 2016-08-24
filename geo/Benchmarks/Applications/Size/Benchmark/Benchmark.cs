using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Size.Interfaces;
using Newtonsoft.Json.Linq;


#pragma warning disable 1998

namespace Size.Benchmarks
{
    public class Benchmark : IBenchmark
    {
        // name of this benchmark
        public string Name { get { return "size"; } }

        // list of scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] scenarios = new IScenario[] 
        {
            
           new SizeScenario("dbg-", 1,1,1,1,1,1,1,int.MaxValue,"VolatileBaseline"),
           new SizeScenario("dbg-", 5,5,5,10,10,7,7,int.MaxValue,"VolatileBaseline"),
           new SizeScenario("dbg-", 5,5,1,5,1,1,1,1,"PersistentBaseline"),
           new SizeScenario("dbg-", 5,5,5,10,10,7,7,3,"PersistentBaseline"),
        };

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {
            return new SizeScenario(json.ToString(), seed);
        }


        // parsing of http requests - not necessary, we do not separate lg from front end
        public IRequest ParseRequest(string verb, IEnumerable<string> urlpath, NameValueCollection arguments, string body)
        {
            throw new NotImplementedException();
        }

    }


}
