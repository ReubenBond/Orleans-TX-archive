
using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks
{
    public class BenchmarkList  
    {

        public BenchmarkList()
        {
            //---------------------------------------------------------------------------------
            // To add a new benchmark:
            // - add it to this list
            // - add a reference for the benchmark dll to this project
            // - add a reference for both interface and grain dll to the Orleans.Silos project

            Register(new Hello.Benchmarks.Benchmark());
            Register(new Size.Benchmarks.Benchmark());
            Register(new Comp.Benchmarks.LatencyBenchmark());
            Register(new Comp.Benchmarks.ThroughputBenchmark());
            Register(new Comp.Benchmarks.ChirperBenchmark());
            Register(new Accounts.Benchmarks.LatencyBenchmark());
            Register(new Accounts.Benchmarks.ThroughputBenchmark());
            Register(new Transfer.Benchmarks.ThroughputBenchmark());
            Register(new Transfer.Benchmarks.LatencyBenchmark());
            Register(new TPCC.Benchmarks.ThroughputBenchmark());
            Register(new TPCC.Benchmarks.LatencyBenchmark());

            //----------------------------------------------------------------------------------
        }

        private Dictionary<string, IBenchmark> benchmarks = new Dictionary<string, IBenchmark>();

        public IEnumerable<IBenchmark> Benchmarks { get { return benchmarks.Values;  } }

        public IBenchmark ByName(string name) {
            IBenchmark bm = null;
            benchmarks.TryGetValue(name, out bm);
            return bm;
        }

        private void Register(IBenchmark benchmark)
        {
            var name = benchmark.Name;

            if (benchmarks.ContainsKey(name))
                throw new ArgumentException("duplicate benchmark name");

             for (int i = 0; i < name.Length; i++)
                if (!  (char.IsLower(name, i) || (char.IsDigit(name, i))))
                    throw new ArgumentException("benchmark name must contain lowercase letters and digits only");

            benchmarks.Add(benchmark.Name, benchmark);
        }


        
    }
}
