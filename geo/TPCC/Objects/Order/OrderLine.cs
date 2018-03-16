using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;


namespace TPCC.Operations.Order
{
    [Serializable, Immutable]
    public class OrderLine
    {
        public string SupplyingWarehouseId { get; set; }

        public string ItemId { get; set; }

        public int Quantity { get; set; }

        public DateTime EntryDate { get; set; }

        public DateTime DeliveryDate { get; set; }

        public double Amount { get; set; }

        public string DistrictInfo { get; set; }

    }

}
