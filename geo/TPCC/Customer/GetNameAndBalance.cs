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
    public class GetInfo : CustomerOperation, IReadValueOperation<CustomerState, GetInfo.Response>
    {
        [Serializable]
        public struct Response
        {
            public string CustomerLastName;

            public string CustomerFirstName;

            public string CustomerMiddleName;

            public string LatestOrderId;

            public double CustomerBalance;
        }

        public Response Execute(CustomerState state)
        {
            return new Response()
            {
                CustomerLastName = state.CustomerInfo.LastName,
                CustomerMiddleName = state.CustomerInfo.MiddleName,
                CustomerFirstName = state.CustomerInfo.FirstName,
                LatestOrderId = state.LatestOrderId,
                CustomerBalance = state.CustomerInfo.Balance,
            };
        }
    }
}