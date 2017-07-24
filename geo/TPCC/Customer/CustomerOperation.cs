using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// TODO: implement the following operations.
//  get_order_info
//  get_by_lastname
//  new_payment
//  update_data(amount)
//  get_info
//  order_was_delivered

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// Base class for all operations targeting customers.
    /// </summary>
    [Serializable]
    public abstract class CustomerOperation : IStorageOperation<CustomerState>
    {
        public Guid CustomerId;

        public string Key => CustomerId.ToString();
    }

    [Serializable]
    public class CustomerState
    {
        public Guid CustomerId;
        public String Data;
        public double Discount;
        public double Credit;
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
        public int LatestOrder;
    }
}
