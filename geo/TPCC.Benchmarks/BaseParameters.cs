using GeoBenchmarks.Common;
using GeoBenchmarks.Operations;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace TPCC.Benchmarks
{

    [Serializable]
    public class BaseParameters
    {

        //ToDo: read spec 2.6.1 to change this. We use 0 for experiments and 1 for db population.
        public int Constant { get; set; }

        /// <summary>
        /// Which operation should be used for the benchmark.
        /// </summary>
        public BenchmarkOperation BenchmarkOperation { get; set; }

        /// <summary>
        /// Number of times to retry an operation/transaction
        /// </summary>
        public int NumRetries { get; set; }
        /// <summary>
        /// Run a mixed workload of all transactions according to the TPCC spec.
        /// If true, this ignores the "BenchmarkOperation" parameter.
        /// Otherwise, that parameter is used to run unique transaction benchmarks.
        /// </summary>
        public bool IsTpccWorkload { get; set; }

        /// <summary>
        /// Use Random (true) or NuRand (false) function.
        /// </summary>
        public bool IsDebugTest { get; set; }

        /// <summary>
        /// Initialize (populate) the DB or not.
        /// </summary>
        public bool InitializeDB { get; set; }

        /// <summary>
        /// Show tracing or not.
        /// </summary>
        public bool commentsOn { get; set; }

        /// <summary>
        /// Number of Warehouses
        /// </summary>
        public int NumberOfWarehouses { get; set; }

        /// <summary>
        /// Number of Districts
        /// </summary>
        public int NumberOfDistricts { get; set; }

        /// <summary>
        /// Number of customers per district
        /// </summary>
        public int CustomersPerDistrict { get; set; }

        /// <summary>
        /// Number of Items
        /// </summary>
        public int NumberOfItems { get; set; }

        /// <summary>
        /// All stock/item info is partitioned into this amount of grains.
        /// Used for not keeping a grain per item/stock entry, which causes
        /// large activation/deactivation overhead.
        /// </summary>
        public int ItemGrainBuckets { get; set; }

        /// <summary>
        /// The grain mode
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public GrainImplementations Implementation { get; set; }

        /// <summary>
        /// set character flags to control tracing options
        /// </summary>
        public string TraceFlags { get; set; } = "";
   
        public const char TraceRequestLoops = 'l';
        public const char TraceTransactionalState = 't';

        /// <summary>
        /// the random seed for this scenario
        /// if not explicitly specified, or specified as zero, it is filled
        /// in automatically
        /// </summary>
        public int RandomSeed { get; set; }

        /// <summary>
        /// Initializes the random seed to use for the scenario
        /// </summary>
        public void SetDefaultRandomSeed(TestCoordinates coordinates)
        {
            if (RandomSeed == 0)
            {
                RandomSeed = new Random(coordinates.testname.GetHashCode() + coordinates.scenarioindex).Next();
            }
        }

    }
}
