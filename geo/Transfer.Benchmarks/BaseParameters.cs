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
        /// The grain implementation to use for the accounts
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public GrainImplementations Implementation { get; set; }

        /// <summary>
        /// The mode in which to execute the operation
        /// </summary>
        [JsonConverter(typeof(StringEnumConverter))]
        public ExecutionMode Mode { get; set; }

        /// <summary>
        /// If not zero, then all accounts are bucketed into this many buckets
        /// </summary>
        public int NumAccountBuckets { get; set; }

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
