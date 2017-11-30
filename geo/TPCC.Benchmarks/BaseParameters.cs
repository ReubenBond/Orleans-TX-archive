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
using Orleans.Runtime;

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
        /// If true, transactions access all grains in a total order
        /// </summary>
        public bool AvoidDeadlocks { get; set; }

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

                var pSeverity = TraceFlags.Contains(BaseParameters.TraceTransactionParticipants)
                    || TraceFlags.Contains(BaseParameters.TraceTransactionParticipantsVerbose)
                    ? Severity.Verbose2 : Severity.Info;
                yield return new KeyValuePair<string, Severity>("TransactionalStateGrain`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateGrain`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalStateGrain`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalJournaledStateGrain`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalStateGrainBucket`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateGrainBucket`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalStateGrainBucket`1.store", pSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalJournaledStateGrainBucket`1.store", pSeverity);

                var nSeverity = TraceFlags.Contains(BaseParameters.TraceTransactionParticipantsVerbose) ? Severity.Verbose2 :
                   TraceFlags.Contains(BaseParameters.TraceTransactionParticipants) ? Severity.Verbose : Severity.Info;
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateGrain2`1.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalJournaledStateGrain2`1.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateGrain2Bucket`1.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("ValueTransactionalJournaledStateGrain2Bucket`1.store", nSeverity);
                yield return new KeyValuePair<string, Severity>("TransactionalJournaledStateQueue2.store", nSeverity);

                var tsSeverity = TraceFlags.Contains(BaseParameters.TraceOrleansTaskScheduler) ? Severity.Verbose2 : Severity.Info;
                yield return new KeyValuePair<string, Severity>("Scheduler.OrleansTaskScheduler", tsSeverity);

            }
        }
    }
}
