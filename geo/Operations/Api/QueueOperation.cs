using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IQueueOperation
    {

    }

    [Serializable]
    public class QueueState
    {
        public Queue<IUpdateOperation> Queue = new Queue<IUpdateOperation>();
    }

    [Serializable, Immutable]
    public class QueueOperation : IQueueOperation, IUpdateOperation<QueueState>
    {
        public String QueueName { get; set; }

        public string Bucket => null;

        public string Key => QueueName.ToString();

        public IUpdateOperation Operation { get; set; }

        public void Execute(QueueState state)
        {
            state.Queue.Enqueue(Operation);
        }
    }
}
