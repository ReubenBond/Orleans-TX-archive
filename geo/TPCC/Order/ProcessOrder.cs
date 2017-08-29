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
    public class ProcessOrder : OrderOperation, IUpdateOperation<OrderState>
    {
        public string warehouseId;
        public string CarrierId;
        public DateTime DeliveryDateTime;
        public void Execute(OrderState state)
        {
            state.CarrierId = CarrierId;
            foreach (OrderLine orderLine in state.OrderLines)
                if (orderLine.SupplyingWarehouseId == warehouseId)
                    orderLine.DeliveryDate = DeliveryDateTime;
        }
    }
}