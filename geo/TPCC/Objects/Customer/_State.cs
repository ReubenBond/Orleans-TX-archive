using Operations;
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

}
