using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    /// <summary>
    /// Information stored for each order.
    /// </summary>
    [Serializable]
    public class OrderState
    {
        public string OrderId { get; set; }
        public string DistrictId { get; set; }
        public string WarehouseId { get; set; }
        public string CustomerId { get; set; }
        public DateTime EntryDate { get; set; }
        public string CarrierId { get; set; } 
        public bool AllLocal { get; set; }
        public List<OrderLine> OrderLines { get; set; }
        public double TotalAmount { get; set; }

        public override string ToString()
        {
            return $"OrderId = {OrderId}, " +
                $"DistrictId = {DistrictId}, " +
                $"WarehouseId = {WarehouseId}, " +
                $"CustomerId = {CustomerId}, " +
                $"EntryDate = {EntryDate}, " +
                $"CarrierId = {CarrierId}, " +
                $"TotalAmount = {TotalAmount}, " +
                $"OrderLines: \n = {OrderLines.ToString()}, ";
        }
    }

    /// <summary>
    /// Base class for all operations targeting orders.
    /// </summary>
    [Serializable]
    public abstract class OrderOperation : IStorageOperation<OrderState>
    {
        /// <summary>
        /// Orders are keyed by a globally unique order id
        /// </summary>
        public string Key => OrderId;

        /// <summary>
        /// format: WNN-CNNNN-ONNNNN 
        /// (30k orders per warehouse, assuming each client won't have more than 10k), 
        /// example: W00-O25000 is order 25001 from client 2 at warehouse1
        /// </summary>
        public string OrderId { get; set; }
    }
}
