using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public class TestSummary
    {
        public BenchmarkSelection benchmark;

        public TestConfiguration configuration;

        public RuntimeConfiguration runtimeConfiguration;

        public TestCoordinates coordinates;

        public JObject parameters;

        public JObject results;

    }
}
