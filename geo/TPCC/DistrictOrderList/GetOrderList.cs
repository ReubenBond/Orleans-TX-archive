using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;

namespace TPCC.Operations.DistrictOrderList
{
    [Serializable, Immutable]
    public class GetOrderList : DistrictOrderListOperation, IReadOperation<OrderListState, List<string>>
    {
        // return the orderlist for the district.
        public List<string> Execute(OrderListState state)
        {
            return state.OrderList;
        }
    }
}