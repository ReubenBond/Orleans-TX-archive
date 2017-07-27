using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    public class OrderLine
    {
        public Guid OrderLineId { get; set; }

        public Guid SupplyingWarehouseId { get; set; }

        public int ItemId;

        public int Quantity { get; set; }

        public DateTime EntryDate { get; set; }

        public DateTime DeliveryDate { get; set; }
    }

}
