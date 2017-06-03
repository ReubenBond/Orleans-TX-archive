using GeoBenchmarks.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
#pragma warning disable 1998

namespace Hello.Benchmarks
{
    public class Benchmark : IBenchmark
    {
        // name of this benchmark
        public string Name { get { return "hello"; } }

        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            // json deserialization of the parameters gives us a factory to create the benchmark
            var parameters = HelloParameters.Parse(jsonParameters);
            return parameters.CreateScenario();
        }
    }
}
