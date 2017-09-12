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
            try
            {
                return state.NewOrderQueue.Dequeue();
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}