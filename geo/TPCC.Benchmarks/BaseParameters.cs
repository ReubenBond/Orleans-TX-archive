using GeoBenchmarks.Common;
using Operations;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Orleans.Runtime;

namespace TPCC.Benchmarks
{

    [Serializable]
    public class BaseParameters : TPCC.Operations.Parameters
    {

        /// <summary>
        /// Which operation should be used for the benchmark.
        /// </summary>
        public BenchmarkOperation BenchmarkOperation { get; set; }

        /// <summary>
        /// Number of times to retry an operation/transaction
        /// </summary>
        public int NumRetries { get; set; }

        /// <summary>
        /// Initialize (populate) the DB or not.
        /// </summary>
        public bool InitializeDB { get; set; }

        /// <summary>
        /// The grain mode
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public GrainImplementations Implementation { get; set; }

        /// <summary>
        /// set character flags to control tracing options
        /// </summary>
        public string TraceFlags { get; set; } = "";

        public int OperationTraceSampling { get; set; } = 1000;

        /// <summary>
        /// Max of concurrent operations during initialization
        /// </summary>
        public int InitWarehouseParallelism { get; set; } = 5;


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

        public const char TraceInitialization = 'i';
        public const char TraceRequestLoops = 'l';
        public const char TraceTransactionParticipants = 'p';
        public const char TraceTransactionParticipantsVerbose = 'P';
        public const char TraceTransactionAgent = 'a';
        public const char TraceStorage = 's';
        public const char TraceSampledOperations = 'o';
        public const char TraceAllOperations = 'O';
        public const char TraceOrleansTaskScheduler = 't';

        public IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels
        {
            get
            {
                var oSeverity = TraceFlags.Contains(BaseParameters.TraceAllOperations) ? Severity.Verbose2 : Severity.Verbose;
                yield return new KeyValuePair<string, Severity>("Operations", oSeverity);

                var tSeverity = TraceFlags.Contains(BaseParameters.TraceTransactionAgent) ? Severity.Verbose2 : Severity.Info;
                yield return new KeyValuePair<string, Severity>("TransactionAgent", tSeverity);

                var sSeverity = TraceFlags.Contains(BaseParameters.TraceStorage) ? Severity.Verbose2 : Severity.Info;
                yield return new KeyValuePair<string, Severity>("SimulatedStorage", sSeverity);

                var nSeverity = TraceFlags.Contains(BaseParameters.TraceTransactionParticipantsVerbose) ? Severity.Verbose2 :
                   TraceFlags.Contains(BaseParameters.TraceTransactionParticipants) ? Severity.Verbose : Severity.Info;
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateGrain2.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalStateGrain2.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("BatchingStorage", nSeverity);

                var tsSeverity = TraceFlags.Contains(BaseParameters.TraceOrleansTaskScheduler) ? Severity.Verbose2 : Severity.Info;
                yield return new KeyValuePair<string, Severity>("Scheduler.OrleansTaskScheduler", tsSeverity);

            }
        }
    }
}
