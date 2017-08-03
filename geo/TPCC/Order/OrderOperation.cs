using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    [Serializable]
    public abstract class OrderOperation : IStorageOperation<OrderState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-CNNNN-ONNNNN 
        /// (30k orders per warehouse, assuming each client won't have more than 10k), 
        /// example: W00-C0001-O25000 is order 25001 from client 2 at warehouse1
        /// </summary>
        public string OrderId;

        public string Key => OrderId;
    }

    [Serializable]
    public class OrderState
    {
        public string OrderId;
        public string DistrictId;
        public string WarehouseId;
        public string CustomerId;
        public DateTime EntryDate;
        public string CarrierId;
        public bool AllLocal;
        public List<OrderLine> OrderLines;
        public double TotalAmount;
    }
}
