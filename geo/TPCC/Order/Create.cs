using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public class Create : OrderOperation, IMixedOperation<OrderState, string>
    {
        public string OrderId;
        public string CustomerId;
        public bool AllLocal;
        public double TotalAmount;
        public List<OrderLine> OrderLines;

        public string Execute(OrderState state)
        {
            state.OrderId = OrderId;
            state.CustomerId = CustomerId;
            state.AllLocal = AllLocal;
            state.OrderLines = OrderLines;
            state.TotalAmount = TotalAmount;

            return OrderId;
        }
    }
}