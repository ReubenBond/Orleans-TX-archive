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

namespace Transfer.Benchmarks
{

    [Serializable]
    public class BaseParameters
    {
        public String Prefix { get; set; }

        /// <summary>
        /// Number of account grains
        /// </summary>
        public int Accounts { get; set; }

        /// <summary>
        /// Configure whether the accounts are accessed concurrently or not
        /// </summary>
        public bool AvoidContention { get; set; }

        /// <summary>
        /// Which operation should be used for the benchmark: one of the Bank.* classes.
        /// </summary>
        public BenchmarkOperation BenchmarkOperation { get; set; }

        /// <summary>
        /// The mode in which to execute the transfers
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public GrainImplementations Implementation { get; set; }

        /// <summary>
        /// initial balance of each account
        /// </summary>
        public int InitialBalance { get; set; } = 10000000;

        /// <summary>
        /// amount of money to transfer in each transference.
        /// </summary>
        public int TransferAmount { get; set; } = 1;

        /// <summary>
        /// set character flags to control tracing options
        /// </summary>
        public string TraceFlags { get; set; } = "";

        public const char TraceRequestLoops = 'l';
        public const char TraceTransactionalState = 't';
        public const char TraceTransactionAgent = 'a';
        public const char TraceTransactionParticipants = 'p';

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
