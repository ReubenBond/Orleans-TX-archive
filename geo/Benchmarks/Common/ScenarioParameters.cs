using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    [Serializable]
    public class ScenarioParameters
    {
        // the random seed used in this scenario
        // if not explicitly specified, it is computed from test-wide randomseed plus randomseedoffset
        public int randomseed { get; set; }

        // the random seed used in this scenario
        public int randomseedoffset { get; set; }

        // label for test
        public string label { get; set; }

        // choose subset of datacenters (this is read by conductor)
        public int[] selectdcs { get; set; }

        // the delay between this scenario and the next (ms)
        public int delay { get; set; }

    }
}
