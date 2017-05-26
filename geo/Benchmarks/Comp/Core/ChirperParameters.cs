using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class ChirperParameters : RampParameters
    {

        // bias of geometric distribution (0-100) 0=(no bias) 100-(everybody picks 0)
        public int bias { get; set; }


        // if nonzero, kill a silo once the given number of clients is reached
        public int silokill { get; set; }


        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}-bias{2}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client,
               bias);
        }
    }
     
}
