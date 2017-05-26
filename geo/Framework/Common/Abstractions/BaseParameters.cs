using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// Superclass for all scenario parameter classes.
    /// Defines scenario parameters that are common for all benchmarks.
    /// Is used for JSON test specifications.
    /// </summary>
    [Serializable]
    public class BaseParameters
    {
        /// <summary>
        /// The name of the test, as specified by the test definition
        /// </summary>
        public string testname { get; set; }

        /// <summary>
        /// The index of the scenario within the test
        /// </summary>
        public string scenarioindex { get; set; }

        /// <summary>
        /// an arbitrary user-defined label.
        /// Typically used for creating readable file names and for analytics.
        /// </summary>
        public string label { get; set; }

        /// <summary>
        /// optionally, the list of datacenters to use.
        /// (if not specified, all datacenters that are connected are used).
        /// </summary>
        public string[] datacenters { get; set; }

        /// <summary>
        /// optionally, how many front ends to use in each datacenter.
        /// (if not specified, a number of front ends that is available on all datacenters is used).
        /// </summary>
        public int frontends { get; set; }


        public virtual string ToJson()
        {
            return JsonConvert.SerializeObject(this);
        }

    }
}
