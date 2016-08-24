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

        // how many rounds to exclude for warmup
        public int warmup { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}clients-{2}x{3}-{4}items-{5}{6}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               clients, rounds, period, items, deps, depmode.ToString().Substring(0,3));
        }
    }
}