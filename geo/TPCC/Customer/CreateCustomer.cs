using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class CreateCustomer : CustomerOperation, IMixedOperation<CustomerState, bool>
    {
        public string Last { get; set; }
        public string Middle { get; set; }
        public string First { get; set; }
        public string Street1 { get; set; }
        public string Street2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Zip { get; set; }
        public string Phone { get; set; }
        public DateTime Since { get; set; }
        public string Credit { get; set; }
        public double CreditLimit { get; set; }
        public double Discount { get; set; }
        public double Balance { get; set; }
        public double YTD { get; set; }
        public int paymentCount { get; set; }
        public int deliveryCount { get; set; }
        public string data { get; set; }

        public bool Execute(CustomerState state)
        {
            state.LastName = Last;
            state.MiddleName = Middle;
            state.FirstName = First;
            state.Street1 = Street1;
            state.Street2 = Street2;
            state.City = City;
            state.State = State;
            state.Zip = Zip;
            state.Phone = Phone;
            state.Since = Since;
            state.Credit = Credit;
            state.CreditLimit = CreditLimit;
            state.Discount = Discount;
            state.Balance = Balance;
            state.YTDPayments = YTD;
            state.PaymentCount = paymentCount;
            state.DeliveryCount = deliveryCount;
            state.Data = data;
            return true;
        }
    }
}