using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public class ThroughputResult
    {
        public List<int> numclients { get; set; }
        public List<int[]> started { get; set; }
        public List<int[]> finished { get; set; }
    }
}
