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
    public class CreateCustomer : CustomerOperation, IUpdateOperation<CustomerState>
    {
        public CustomerInfo CustomerInfo { get; set; }
        public double YTD { get; set; }
        public int paymentCount { get; set; }
        public int deliveryCount { get; set; }
        public string Data { get; set; }

        public void Execute(CustomerState state)
        {
            state.CustomerInfo = CustomerInfo;
            state.Data = Data;
            state.YTDPayments = YTD;
            state.PaymentCount = paymentCount;
            state.DeliveryCount = deliveryCount;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}