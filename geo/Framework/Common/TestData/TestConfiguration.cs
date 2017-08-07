using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    [Serializable]
    public class TestConfiguration
    {
        /// <summary>
        /// the list of datacenters to use.
        /// (if not specified, all datacenters that are connected are used).
        /// </summary>
        public string[] datacenters { get; set; }

        /// <summary>
        /// how many front ends to use in each datacenter.
        /// (if not specified, a number of front ends that is available on all datacenters is used).
        /// </summary>
        public int frontends { get; set; }

    }
}
