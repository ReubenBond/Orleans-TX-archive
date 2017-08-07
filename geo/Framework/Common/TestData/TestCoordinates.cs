using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// data that describes the generated "coordinates" of a scenario being run
    /// </summary>
    [Serializable]
    public class TestCoordinates
    {
        /// <summary>
        /// The name of the benchmark that was used for this test
        /// </summary>
        public string benchmark { get; set; }

        /// <summary>
        /// The index of the scenario within the test
        /// </summary>
        public int scenarioindex { get; set; }

        /// <summary>
        /// Whether this is the last scenario in the test
        /// </summary>
        public bool islastscenario { get; set; }

        /// <summary>
        /// The name that was given to this scenario (used for trace file names)
        /// </summary>
        public string scenarioname { get; set; }

        /// <summary>
        /// The time-stamped name of the test, as used for the result folder
        /// </summary>
        public string testname { get; set; }

        /// <summary>
        /// A randomly generated identifier
        /// </summary>
        public string id { get; set; }


    }
}
