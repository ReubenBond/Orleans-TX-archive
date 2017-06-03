using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public class TestSpecification
    {
        /// <summary>
        /// The benchmark to use for this test
        /// </summary>
        public BenchmarkSelection benchmark;

        /// <summary>
        /// Default parameters to use for the scenarios
        /// </summary>
        public JObject prototype;

        /// <summary>
        /// The parameters for each of the scenarios to run
        /// </summary>
        public List<JObject> scenarios;
    }

   
}
