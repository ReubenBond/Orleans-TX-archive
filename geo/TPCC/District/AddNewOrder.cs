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
    public class GetTaxAndGetSetNextOrderId : DistrictOperation, IMixedOperation<DistrictState, Tuple<double, string>>
    {
        public Tuple<double, string> Execute(DistrictState state)
        {
            // CREATE THE NEW ORDER'S ID
            string NewOrderId = Support.createOrderId(DistrictId, state.NextOrderId);
            state.NextOrderId++;
            return new Tuple<double, string>(state.Tax, NewOrderId);
        }
    }

}