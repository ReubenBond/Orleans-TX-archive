using Orleans.Serialization;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Runtime
{
    public class SimulationTransactionLogStorage : ITransactionLogStorage
    {
        private static readonly Task<CommitRecord> NullCommitRecordTask = Task.FromResult<CommitRecord>(null);

        private long startRecordValue;
        private SerializationManager sm;

        public SimulationTransactionLogStorage(SerializationManager sm)
        {
            startRecordValue = 50000;
            this.sm = sm;
        }

        public Task Initialize()
        {
            return Task.CompletedTask;
        }

        public Task<CommitRecord> GetFirstCommitRecord()
        {
            return NullCommitRecordTask;
        }

        public Task<CommitRecord> GetNextCommitRecord()
        {
            return NullCommitRecordTask;
        }

        public Task<long> GetStartRecord()
        {
            return Task.FromResult(startRecordValue);
        }

        public Task UpdateStartRecord(long transactionId)
        {
            startRecordValue = transactionId;

            return Task.CompletedTask;
        }

        public Task Append(IEnumerable<CommitRecord> commitRecords)
        {
            if (RuntimeConfiguration.Instance.ModelSerialization)
            {
                // simulate CPU load
                var bytes = sm.SerializeToByteArray(commitRecords);
            }

            return Task.Delay(RuntimeConfiguration.Instance.SimulatedTMLogDelay);
        }

        public Task TruncateLog(long lsn)
        {
            return Task.Delay(RuntimeConfiguration.Instance.SimulatedTMLogDelay);
        }
    }
}

