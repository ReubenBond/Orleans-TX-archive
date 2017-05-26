using Comp.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class LatencyParameters : CompParameters
    {
       // number of robots
        public int robots { get; set; }

        // number of requests per robot per second
        public int rate { get; set; }
 
        // number of seconds to run
        public int duration { get; set; }

        // warmup seconds
        public int warmup { get; set; }

        // cooldown seconds
        public int cooldown { get; set; }

        // a short human-readable string describing the test, used for filenames and in display
        public override string ToString()
        {
            return string.Format("{0}{1}-{2}{8}robots-{3}x{4}rounds-{5}items-{6}dep-{7}",
               string.IsNullOrEmpty(label) ? "" : (label + "-"),
               client, robots, duration, rate, items, deps, depmode.ToString().Substring(0, 3), runClientsInSilo ? "silo" : "client");
        }

     


    }
}