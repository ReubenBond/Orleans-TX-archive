using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public class LatencyParameters : BaseParameters
    {
        // number of updates by each client
        public int rounds { get; set; }

        // number of milliseconds between rounds
        public int period { get; set; }

        // how many rounds to skip at beginning (to account for warming effects)
        public int skip { get; set; }

        // how many rounds to chop at end (to account for robots finishing non-simultaneously)
        public int chop { get; set; }

        // what kind of client to use : "Polling" | "Pushing" | "Reactive"
        public string client { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}clients-{2}x{3}-{4}items-{5}{6}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               clients, rounds, period, items, deps, depmode.ToString().Substring(0,3));
        }
    }
}