using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public class ThroughputParameters : BaseParameters
    {
        // number of clients per robot to start with
        public int startclients { get; set; }

        // maximum number of clients per robot to run
        public int maxclients { get; set; }

        // number of clients per robot increased per step
        public int stepclients { get; set; }

        // the duration of a step
        public TimeSpan stepduration { get; set; }

        // the window (= number of steps) to count the number of requests in
        public int throughputwindow { get; set; }

    }
}
