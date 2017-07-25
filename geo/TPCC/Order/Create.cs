using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public class Create : OrderOperation, IMixedOperation<OrderState, Guid>
    {
        public Guid OrderId;
        public Guid CustomerId;
        public bool AllLocal;
        public List<OrderLine> OrderLines;

        public Guid Execute(OrderState state)
        {
            state.OrderId = OrderId;
            state.CustomerId = CustomerId;
            state.AllLocal = AllLocal;
            state.OrderLines = OrderLines;

            return OrderId;
        }
    }
}