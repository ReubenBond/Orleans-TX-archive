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
        public string CustomerId;

        public string Key => CustomerId;
    }

    [Serializable]
    public class CustomerState
    {
        public string CustomerId;
        public String Data;
        public double Discount;
        public String Credit;
        public String LastName;
        public String FirstName;
        public String MiddleName;
        public String Street1;
        public String Street2;
        public String City;
        public String State;
        public String Zip;
        public String Phone;
        public DateTime Since;
        public double CreditLimit;
        public double Balance;
        public double YTDPayments;
        public int PaymentCount;
        public int DeliveryCount;
        public string LatestOrderId;
    }
}
