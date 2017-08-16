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
    public class ProcessOrder : OrderOperation, IReadOperation<OrderState, Tuple<bool, string>>
    {
        public string CarrierId;
        public DateTime DeliveryDateTime;
        public Tuple<bool, string> Execute(OrderState state)
        {
            state.CarrierId = CarrierId;
            foreach (OrderLine orderLine in state.OrderLines)
            {
                orderLine.DeliveryDate = DeliveryDateTime;
            }
            return new Tuple<bool, string>(true, $"Order {OrderId} delivery processed!");
        }
    }
}