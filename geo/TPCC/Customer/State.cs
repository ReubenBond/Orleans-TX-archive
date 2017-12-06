using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Concurrency;

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// The state stored for each customer.
    /// </summary>
    [Serializable]
    public struct CustomerState
    {
        public String Data { get; set; }
        public CustomerInfo CustomerInfo { get; set; }
        public double YTDPayments { get; set; }
        public int PaymentCount { get; set; }
        public int DeliveryCount { get; set; }
        public string LatestOrderId { get; set; }
    }

    /// <summary>
    /// Base class for all operations targeting customers.
    /// </summary>
    [Serializable, Immutable]
    public abstract class CustomerOperation : IStorageOperation<CustomerState>
    {
        /// <summary>
        /// Customer states are keyed by a customer id that is globally unique
        /// </summary>
        public string Key => CustomerId;

        /// <summary>
        /// format WNN-DN-CNNNN (max of 3k customers per district), 
        /// example: W00-D0-C2500 is customer 2501 from district 1 and warehouse1
        /// </summary>
        public string CustomerId { get; set; }

    }


}
