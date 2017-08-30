using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
namespace TPCC.Operations.DistrictOrderList
{
    //used by init.
    [Serializable, Immutable]
    public class Create : DistrictOrderListOperation, IUpdateOperation<OrderListState>
    {
        // adds an order to the list and keeps the list size at a maximum constant.
        public List<string> OrderIdList { get; set; }
        public void Execute(OrderListState state)
        {
            state.OrderList = OrderIdList;
        }
    }
}