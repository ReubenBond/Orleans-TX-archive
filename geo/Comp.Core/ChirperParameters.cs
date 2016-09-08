using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class ChirperParameters : ThroughputParameters
    {
        // the ratio of updates of all the requests made in percent
        // 0 <= updateratio <= 100
        public int updateratio { get; set; }
    }
}
