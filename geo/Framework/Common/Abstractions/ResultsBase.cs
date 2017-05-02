using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// Superclass for all result classes.
    /// Is used for JSON result files, together with the parameters.
    /// </summary>
    [Serializable]
    public class ResultsBase
    {
        /// <summary>
        /// The name of the benchmark that was used for this test
        /// </summary>
        public string benchmark;

        /// <summary>
        /// The name that was given to this scenario (used for trace file names)
        /// </summary>
        public string scenarioname;


    }
}
