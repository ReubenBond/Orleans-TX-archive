using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public class DequeueNewOrder : DistrictNewOrderQueueOperation, IMixedOperation<NewOrderQueueState, string>
    {
        public string NewOrderId { get; set; }
        public string Execute(NewOrderQueueState state)
        {
            return state.NewOrderQueue.Dequeue();
        }
    }
}