using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Order
{
    /// <summary>
    /// Base class for all operations targeting orders.
    /// </summary>
    [Serializable]
    public abstract class OrderOperation : StorageOperation<OrderState>
    {
        /// <summary>
        /// Orders are keyed by a globally unique order id
        /// </summary>
        public override string Key => OrderId;

        /// <summary>
        /// format: WNN-CNNNN-ONNNNN 
        /// (30k orders per warehouse, assuming each client won't have more than 10k), 
        /// example: W00-O25000 is order 25001 from client 2 at warehouse1
        /// </summary>
        public string OrderId { get; set; }
    }
}
