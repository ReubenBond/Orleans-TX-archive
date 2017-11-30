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
    public class SetLatestOrderIdAndGetInfo : CustomerOperation, IUpdateValueOperation<CustomerState, SetLatestOrderIdAndGetInfo.Response>
    {
        public string NewOrderId { get; set; }

        [Serializable]
        public struct Response
        {
            public double CustomerDiscount;
            public string CustomerLastName;
            public string CustomerCredit;
        }

        public Response Execute(CustomerState state, out CustomerState newState)
        {
            newState = state;
            newState.LatestOrderId = NewOrderId;

            return new Response()
            {
                CustomerDiscount = state.CustomerInfo.Discount,
                CustomerLastName = state.CustomerInfo.LastName,
                CustomerCredit = state.CustomerInfo.Credit
            };
        }
    }
}