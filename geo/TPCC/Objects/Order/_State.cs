using Operations;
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
}
