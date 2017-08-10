using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Benchmarks
{
    public enum BenchmarkOperation
    {
        Deposit,
        AccountToAccountTransfer,
        ParallelAccountToAccountTransfer,
        NoOperation,
        SetBalance,
        OperationlessSetBalance,
        DepositWithdrawTransfer
    }

    [Serializable]
    public class ThroughputParameters : BaseParameters
    {
        public String Prefix;

        /// <summary>
        /// Which operation should be used for the benchmark: one of the Bank.* classes.
        /// </summary>
        public BenchmarkOperation BenchmarkOperation { get; set; }

        /// <summary>
        /// Configure whether or not we should avoid contention in the benchmark execution.
        /// </summary>
        public bool AvoidContention { get; set; }

        /// <summary>
        /// Latency in ms above which a request is no longer counted towards throughput
        /// </summary>
        public int LatencyLimit { get; set; }
        
        // standard ramp parameters for template:

        /// <summary>
        /// The initial load (number of concurrent requests) at which the test starts
        /// </summary>
        public int StartLoad { get; set; }

        /// <summary>
        /// The peak load (number of concurrent requests) reached during the test
        /// </summary>
        public int MaxLoad { get; set; }

        /// <summary>
        /// The time (in seconds) to go from StartLoad to MaxLoad
        /// </summary>
        public int RampDuration { get; set; }

        /// <summary>
        /// The time (in seconds) to stay at MaxLoad before ending the test
        /// </summary>
        public int HoldDuration { get; set; }

        /// <summary>
        /// The resolution at which to report the load (is rounded to multiples of this)
        /// </summary>
        public int Resolution { get; set; }

        /// <summary>
        /// The window (in seconds) to use for measuring throughput
        /// </summary>
        public int ThroughputWindow { get; set; }
        
        public TimeSpan EstimatedDuration()
        {
            return TimeSpan.FromSeconds(RampDuration + HoldDuration);
        }

        /// <summary>
        /// a short human-readable string describing the test, used for filenames and in display
        /// </summary>
        public override string ToString()
        {
            return string.Format($"{Prefix}-{MaxLoad}maxload-{Accounts}accounts-{AvoidContention}avoid-{LatencyLimit}latencylimit-{base.RandomSeed}seed-{base.Implementation}-{BenchmarkOperation}");
        }
    }
}
