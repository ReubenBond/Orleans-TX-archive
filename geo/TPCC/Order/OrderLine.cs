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
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-ONNNNN-LNN (15 order lines max per order), 
        /// example: W00-O25000-L00 is order line 1 from order 25001 at warehouse 1
        /// </summary>
        public string OrderLineId { get; set; }

        public string SupplyingWarehouseId { get; set; }

        public string ItemId { get; set; }

        public int Quantity { get; set; }

        public DateTime EntryDate { get; set; }

        public DateTime DeliveryDate { get; set; }

        public double Amount { get; set; }

        public string DistrictInfo { get; set; }

    }

}
