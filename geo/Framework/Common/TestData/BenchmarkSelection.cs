using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    /// <summary>
    /// data that selects a test to run
    /// </summary>
    public class BenchmarkSelection
    {
        /// <summary>
        /// The CLR type name of the benchmark type
        /// </summary>
        public string type;

        /// <summary>
        /// The CLR assembly name that contains the benchmark type
        /// </summary>
        public string assembly;


        public IBenchmark Create()
        {
            return (IBenchmark)Activator.CreateInstance(assembly, type).Unwrap();
        }

    }
}
