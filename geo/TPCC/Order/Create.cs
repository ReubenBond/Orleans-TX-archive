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
    public class Create : OrderOperation, IMixedOperation<OrderState, Tuple<bool, string>>
    {
        public string DistrictId { get; set; }
        public string CustomerId { get; set; }
        public bool AllLocal { get; set; }
        public double TotalAmount { get; set; }
        public List<OrderLine> OrderLines { get; set; }
        public string CarrierId { get; set; }

        public Tuple<bool, string> Execute(OrderState state)
        {
            try
            {
                state.OrderId = this.OrderId;
                state.DistrictId = DistrictId;
                state.CarrierId = CarrierId;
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