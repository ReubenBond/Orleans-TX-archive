using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public class EnqueueNewOrder : DistrictNewOrderQueueOperation, IUpdateOperation<NewOrderQueueState>
    {
        public string NewOrderId { get; set; }

        public void Execute(NewOrderQueueState state)
        {
            state.NewOrderQueue.Enqueue(NewOrderId);
        }
    }
}