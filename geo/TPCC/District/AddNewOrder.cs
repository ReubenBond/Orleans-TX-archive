using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable, Immutable]
    public class GetTaxAndGetSetNextOrderId : DistrictOperation, IUpdateOperation<DistrictState, GetTaxAndGetSetNextOrderId.Response>
    {
        [Serializable]
        public struct Response
        {
            public double DistrictTax;
            public string NewOrderId;
        }

        public Response Execute(DistrictState state)
        {
            // CREATE THE NEW ORDER'S ID
            string NewOrderId = Support.createOrderId(DistrictId, state.NextOrderId);

            state.NextOrderId++;

            return new Response()
            {
                DistrictTax = state.Tax,
                NewOrderId = NewOrderId
            };
        }
    }

}