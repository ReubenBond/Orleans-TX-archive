using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IDequeueOperation : IQueueOperation
    {

    }

    [Serializable, Immutable]
    public class DequeueOperation : IDequeueOperation, IMixedOperation<QueueState, IQueueableOperation>
    {
        public String QueueName { get; set; }

        public string Key => QueueName.ToString();

        public IQueueableOperation Operation { get; set; }

        public IQueueableOperation Execute(QueueState state)
        {
            return state.Queue.Dequeue();
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
