using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    interface ICheckpointHelperGrain : IGrainWithIntegerKey
    {
        Task Checkpoint(List<CheckpointRequest> reqs);
    }

    [Serializable]
    public class CheckpointRequest
    {
        public CheckpointRequest(ITransactionalGrain g)
        {
            this.Grain = g;
            this.TransactionId = new List<long>();
            this.Timestamp = new List<long>();
        }

        public ITransactionalGrain Grain { get; set; }

        public List<long> TransactionId { get; set; }

        public List<long> Timestamp { get; set; }
    }
}
