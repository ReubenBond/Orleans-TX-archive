using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;

namespace TPCC.Operations.DistrictOrderList
{
    [Serializable, Immutable]
    public class AddOrder : DistrictOrderListOperation, IUpdateOperation<OrderListState>
    {
        // adds an order to the list and keeps the list size at a maximum constant.
        public string OrderId { get; set; }
        public void Execute(OrderListState state)
        {
            state.OrderList.Add(OrderId);
            while (state.OrderList.Count > Support.numberOfOrdersForStockLevel)
                state.OrderList.RemoveAt(Support.numberOfOrdersForStockLevel);
        }
    }
}