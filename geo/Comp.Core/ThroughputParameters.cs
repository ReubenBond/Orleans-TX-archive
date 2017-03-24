using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class ThroughputParameters : RampParameters
    {
        // the number of views
        public int views { get; set; }

        // percentage of updates vs reads in percent : [0..100]
        public double updateratio { get; set; }

        //  number of extra ticks to run once maxclients are reached
        public int endticks { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}-{2}percent",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client, updateratio);
        }

        public TimeSpan EstimatedDuration()
        {
            return TimeSpan.FromMilliseconds((((maxclients - startclients) / stepclients) * clientticks + endticks) * stepduration);
        }

    }
}
