using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    [Serializable]
    public class TestSpecification
    {
        /// <summary>
        /// The benchmark to use for this test
        /// </summary>
        public BenchmarkSelection benchmark { get; set; }

        /// <summary>
        /// Default parameters to use for the scenarios
        /// </summary>
        public JObject prototype { get; set; }

        /// <summary>
        /// The parameters for each of the scenarios to run
        /// </summary>
        public List<JObject> scenarios { get; set; }
    }

   
}
