using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    [StatelessWorker]
    class CheckpointHelperGrain : Grain, ICheckpointHelperGrain
    {
        public async Task Checkpoint(List<CheckpointRequest> reqs)
        {
            Task[] tasks = new Task[reqs.Count];
            for (int i = 0; i < reqs.Count; i++)
            {
                tasks[i] = reqs[i].Grain.Commit(reqs[i].TransactionId, reqs[i].Timestamp);
            }

            await Task.WhenAll(tasks);
        }
    }
}
