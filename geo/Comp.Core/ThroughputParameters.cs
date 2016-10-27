using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class ThroughputParameters : BaseParameters
    {
        // number of minirobots to start with
        public int startclients { get; set; }

        // maximum number of minirobots per robot to run
        public int maxclients { get; set; }

        // number of additional minirobots to start after each clientticks*stepduration
        public int stepclients { get; set; }

        // the duration of a step (ms)
        public int stepduration { get; set; }

        // the window (= number of steps) to count the number of requests in
        public int throughputwindow { get; set; }

        // the number of steps in between minirobot creation
        public int clientticks { get; set; }

        // the number of views
        public int views { get; set; }
        // percentage of updates vs reads in percent : [0..100]
        public int updateratio { get; set; }

        //  number of extra ticks to run once maxclients are reached
        public int endticks { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}-{2}clients-{3}in{4}-{5}items-{6}dep-{7}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client, maxclients, stepclients, clientticks*stepduration, items, deps, depmode.ToString().Substring(0, 3));
        }

        public TimeSpan EstimatedDuration()
        {
            return TimeSpan.FromMilliseconds((((maxclients - startclients) / stepclients) * clientticks + endticks) * stepduration);
        }

    }
}
