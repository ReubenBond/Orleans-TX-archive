using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Size.Interfaces;
using Newtonsoft.Json.Linq;


#pragma warning disable 1998

namespace Size.Benchmarks
{
    public class Benchmark : IBenchmark
    {
        // name of this benchmark
        public string Name { get { return "size"; } }


        public IScenario CreateScenario(string jsonParameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            return new SizeScenario(jsonParameters, configuration, coordinates);
        }

 

    }


}
