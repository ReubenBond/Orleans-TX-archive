using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public class Create : OrderOperation, IMixedOperation<OrderState, Tuple<bool, string>>
    {
        public string CustomerId;
        public bool AllLocal;
        public double TotalAmount;
        public List<OrderLine> OrderLines;

        public Tuple<bool, string> Execute(OrderState state)
        {
            try
            {
                state.CustomerId = CustomerId;
                state.AllLocal = AllLocal;
                state.OrderLines = OrderLines;
                state.TotalAmount = TotalAmount;
                return new Tuple<bool, string>(true, OrderId);
            }
            catch (Exception e)
            {
                return new Tuple<bool, string>(false, e.ToString());
            }
        }
    }
}