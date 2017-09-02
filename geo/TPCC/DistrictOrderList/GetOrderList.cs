using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;

namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// return the orderlist for the district.
    /// </summary>
    [Serializable, Immutable]
    public class GetOrderList : DistrictOrderListOperation, IReadOperation<OrderListState, string[]>
    {
        public string[] Execute(OrderListState state)
        {
            return state.OrderList.ToArray();
        }
    }
}