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
        public string Last;
        public string Middle;
        public string First;
        public string Street1;
        public string Street2;
        public string City;
        public string State;
        public string Zip;
        public string Phone;
        public DateTime Since;
        public string Credit;
        public double CreditLimit;
        public double Discount;
        public double Balance;
        public double YTD;
        public int paymentCount;
        public int deliveryCount;
        public string data;
        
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