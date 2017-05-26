using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class RampParameters : CompParameters
    {
        public int startload { get; set; }

        public int maxload { get; set; }

        public int rampduration { get; set; }

        public int holdduration { get; set; }

        public int resolution { get; set; }

        public int throughputwindow { get; set; }


        public TimeSpan EstimatedDuration()
        {
            return TimeSpan.FromSeconds(rampduration + holdduration);
        }
    }
}
