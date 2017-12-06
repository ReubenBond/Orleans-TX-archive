using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public class EnqueueNewOrder : DistrictNewOrderQueueOperation, IUpdateOperation<DistrictNewOrderQueueState>
    {
        public string NewOrderId { get; set; }

        public void Execute(DistrictNewOrderQueueState state)
        {
            state.NewOrderQueue.Enqueue(NewOrderId);
        }
    }
}