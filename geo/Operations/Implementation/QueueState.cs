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
        public Queue<IQueueableOperation> Queue = new Queue<IQueueableOperation>();
    }
}
