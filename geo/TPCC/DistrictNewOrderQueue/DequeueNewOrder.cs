using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public class DequeueNewOrder : DistrictNewOrderQueueOperation, IUpdateOperation<NewOrderQueueState, string>
    {
        public string NewOrderId { get; set; }

        public string Execute(NewOrderQueueState state)
        {
            if (state.NewOrderQueue.Count > 0)
            {
                return state.NewOrderQueue.Dequeue();
            }
            else
            {
                return null;
            }
        }
    }
}