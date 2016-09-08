using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public class ThroughputResult
    {
        public int[] numclients { get; set; }
        public int[] started { get; set; }
        public int[] finished { get; set; }
        public int[] failed { get; set; }
    }
}
