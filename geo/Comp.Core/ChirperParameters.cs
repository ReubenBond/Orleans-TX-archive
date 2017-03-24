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

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client);
        }
    }
}
