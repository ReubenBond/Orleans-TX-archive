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
        public string OrderId { get; set; }
        public string CustomerId { get; set; }
        public bool AllLocal { get; set; }
        public double TotalAmount { get; set; }
        public List<OrderLine> OrderLines { get; set; }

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