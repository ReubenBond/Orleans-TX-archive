using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    [Serializable]
    public class QueueState
    {
        public Queue<IOperation> Queue = new Queue<IOperation>();
    }

    [Serializable, Immutable]
    public class QueueOperation : IUpdateOperation<QueueState>
    {
        public String QueueName { get; set; }

        public string Key => QueueName.ToString();

        public IOperation Operation { get; set; }

        public void Execute(QueueState state)
        {
            state.Queue.Enqueue(Operation);
        }
    }
}
