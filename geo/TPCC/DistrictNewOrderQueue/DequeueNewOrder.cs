using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictNewOrderQueue
{
    [Serializable, Immutable]
    public class DequeueNewOrder : DistrictNewOrderQueueOperation, IMixedOperation<NewOrderQueueState, Tuple<bool, string>>
    {
        public string NewOrderId { get; set; }
        public Tuple<bool, string> Execute(NewOrderQueueState state)
        {
            try
            {
                return new Tuple<bool, string>(true, state.NewOrderQueue.Dequeue());
            }
            catch (InvalidOperationException)
            {
                return new Tuple<bool, string>(false, this.NewDistrictOrderQueueId);
            }
        }
    }
}