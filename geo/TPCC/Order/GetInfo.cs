using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable, Immutable]
    public class GetInfo : OrderOperation, IReadOperation<OrderState, Tuple<string, OrderState>>
    {
        public Tuple<string, OrderState> Execute(OrderState state)
        {
            return new Tuple<string, OrderState> (OrderId, state);
        }
    }
}