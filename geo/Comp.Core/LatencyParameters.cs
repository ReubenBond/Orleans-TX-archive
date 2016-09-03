using Comp.Interfaces;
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

        // whether to run the robots as clients or grains
        public bool runRobotsInSilo { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}-{2}clients-{3}x{4}rounds-{5}items-{6}dep-{7}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client, clients, rounds, period, items, deps, depmode.ToString().Substring(0,3));
        }

        public LatencyParameters() { }
        public LatencyParameters(string label, string client, int clients, int items, int deps, int rounds, int period, DepMode depmode, bool runRobotsInSilo, int randomseedoffset, int pollinterval, int skip = 12, int chop = 5, bool trace = false)
        {
            this.label = label; this.client = client; this.items = items; this.deps = deps; this.rounds = rounds; this.period = period; this.depmode = depmode; this.runRobotsInSilo = runRobotsInSilo; this.skip = skip; this.chop = chop; this.trace = trace; this.randomseedoffset = randomseedoffset; this.pollinterval = pollinterval;
        }
    }
}