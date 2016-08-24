using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
#pragma warning disable 1998

namespace Hello.Benchmarks
{
    public class Benchmark : IBenchmark
    {
        // name of this benchmark
        public string Name { get { return "hello"; } }

        // list of scenarios for this benchmark
        public IEnumerable<IScenario> BuiltinScenarios { get { return scenarios; } }

        private IScenario[] scenarios = new IScenario[] 
        {
            new RobotHello(1,1),
            new RobotHello(4,4),
            new RobotHello(100,1),
            new OrleansHello(1,1),
            new OrleansHello(4,10),
            new ReactiveOrleansHello(1, true, false),
            new ReactiveOrleansHello(2, true, false),
            new ReactiveOrleansHello(10, true, false),
            new TCPHello(0),
            new TCPHello(100),
#if OnGeoBranch
            new ReplicatedOrleansHello(1,1),
            new ReplicatedOrleansHello(4,10),
#endif
        };

        public IScenario CreateScenarioFromJson(JObject json, int seed)
        {
            // select scenario based on matching the name             
            return scenarios
              .Where(s => s.Name.Equals((string) json["select"], StringComparison.CurrentCultureIgnoreCase))
              .FirstOrDefault();
        }



    }
}
