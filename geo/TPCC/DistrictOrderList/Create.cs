using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
namespace TPCC.Operations.DistrictOrderList
{
    /// <summary>
    /// creates and initializes the district order list.
    /// used by init.
    /// </summary>
    [Serializable, Immutable]
    public class Create : DistrictOrderListOperation, IUpdateOperation<OrderListState>
    {
        /// <summary>
        /// The list is filled with initial contents
        /// </summary>
        public string[] InitialContents { get; set; }

        public void Execute(OrderListState state)
        {
            foreach (var x in InitialContents)
                state.Enqueue(x);
        }
    }
}