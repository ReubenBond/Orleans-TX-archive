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
    public class DequeueOperation : IDequeueOperation, IMixedOperation<QueueState, Tuple<IQueueableOperation, int>>
    {
        public String QueueName { get; set; }

        public string Key => QueueName.ToString();

        public IQueueableOperation Operation { get; set; }

        public Tuple<IQueueableOperation, int> Execute(QueueState state)
        {
            var dequeuedOperation = state.Queue.Dequeue();
            var count = state.Queue.Count;
            return new Tuple<IQueueableOperation, int>(dequeuedOperation, count);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
