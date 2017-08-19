using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IEnqueueOperation : IQueueOperation
    {

    }

    [Serializable, Immutable]
    public class EnqueueOperation : IEnqueueOperation, IUpdateOperation<QueueState>
    {
        public String QueueName { get; set; }

        public string Key => QueueName.ToString();

        public IQueueableOperation Operation { get; set; }

        public void Execute(QueueState state)
        {
            state.Queue.Enqueue(Operation);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
