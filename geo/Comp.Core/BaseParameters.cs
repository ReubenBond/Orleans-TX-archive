using Comp.Interfaces;
using GeoBenchmarks.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    // common parameters for all comp benchmark scenarios
    public class BaseParameters : ScenarioParameters
    {
        // what kind of client to use :
        // Latency/ThroughputBenchmark: "PollingNNN" | "Pushing" | "Reactive" | "Query" | "QueryReactive" | "QueryReactiveDisposed" | "Mutation" |
        // ChirperBenchmark: "ChirperPollingNNN" | "ChirperPushing" | "ChirperReactive"
        public string client { get; set; }

        // number of robots used
        public int robots { get; set; }

        // number of item grains
        public int items { get; set; }

        // number of dependencies that each item has
        public int deps { get; set; }

        // how the dependencies are combined in the computation
        [JsonConverter(typeof(StringEnumConverter))]
        public DepMode depmode { get; set; }

        // string of character flags for enabling/disabling trace settings
        // M - minirobots
        // V - views
        // C - chirper stats
        // 1,2,3 - verbose,verbose2,verbose3 for reactive framework code
        public string trace { get; set; }

        // whether to run the robots as clients or grains
        public bool runClientsInSilo { get; set; }

        // the extra delay to add at the end of a scenario (ms)
        public int delay { get; set; }

        char[] digits = "0123456789".ToArray();

        public string clientname {
            get {
                var pos = client.IndexOfAny(digits);
                return pos == -1 ? client : client.Substring(0, pos);
            }
        }

        // the polling interval, for polling clients
        public int pollinterval
        {
            get
            {
                var pos = client.IndexOfAny(digits);
                return pos == -1 ? 0 : int.Parse(client.Substring(pos));
            }
        }
    



    }
}
