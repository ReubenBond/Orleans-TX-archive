using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// adds an order to the list and keeps the list size at a maximum constant.
    /// </summary>
    [Serializable, Immutable]
    public class AddOrder : DistrictOrderListOperation, IUpdateOperation<OrderListState>
    {
        public string OrderId { get; set; }

        public void Execute(OrderListState state)
        {
            state.Enqueue(OrderId);

            if (state.Count > Support.numberOfOrdersForStockLevel)
                state.Dequeue();              
        }
    }
}