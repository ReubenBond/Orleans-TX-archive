using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// TODO: implement the following operations.
//  get_order_info
//  get_by_lastname
//  update_data(amount)

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// Base class for all operations targeting customers.
    /// </summary>
    [Serializable]
    public abstract class CustomerOperation : IStorageOperation<CustomerState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-CNNNN (max of 3k customers per district), 
        /// example: W00-D0-C2500 is customer 2501 from district 1 and warehouse1
        /// </summary>
        public string CustomerId { get; set; }

        public string Key => CustomerId;
    }
    [Serializable]
    public class CustomerInfo
    {
        public double Discount { get; set; }
        public String Credit { get; set; }
        public String LastName { get; set; }
        public String FirstName { get; set; }
        public String MiddleName { get; set; }
        public String Street1 { get; set; }
        public String Street2 { get; set; }
        public String City { get; set; }
        public String State { get; set; }
        public String Zip { get; set; }
        public String Phone { get; set; }
        public DateTime Since { get; set; }
        public double CreditLimit { get; set; }
        public double Balance { get; set; }

    }
    [Serializable]
    public class CustomerState
    {
        public String Data { get; set; }
        public CustomerInfo CustomerInfo { get; set; }
        public double YTDPayments { get; set; }
        public int PaymentCount { get; set; }
        public int DeliveryCount { get; set; }
        public string LatestOrderId { get; set; }

    }
}
