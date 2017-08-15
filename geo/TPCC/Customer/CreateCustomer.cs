using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable, Immutable]
    public class CreateCustomer : CustomerOperation, IMixedOperation<CustomerState, Tuple<bool, string>>
    {
        public CustomerInfo CustomerInfo { get; set; }
        public double YTD { get; set; }
        public int paymentCount { get; set; }
        public int deliveryCount { get; set; }
        public string Data { get; set; }

        public Tuple<bool, string> Execute(CustomerState state)
        {

            try
            {
                state.CustomerInfo = CustomerInfo;                
                state.Data = Data;
                state.YTDPayments = YTD;
                state.PaymentCount = paymentCount;
                state.DeliveryCount = deliveryCount;
                return new Tuple<bool, string>(true, state.CustomerInfo.Balance.ToString());
            }
            catch (Exception e)
            {

                return new Tuple<bool, string>(false, e.ToString());
            }
        }
    }
}