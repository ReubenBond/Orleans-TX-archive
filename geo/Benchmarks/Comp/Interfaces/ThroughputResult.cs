using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public class ThroughputResult
    {
        public long[] numclients { get; set; }
        public long[] started { get; set; }
        public long[] finished { get; set; }
        public long[] failed { get; set; }
    }
}
