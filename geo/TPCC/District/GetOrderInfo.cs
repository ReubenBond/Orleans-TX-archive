using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class GetOrderInfo : DistrictOperation, IMixedOperation<DistrictState, Tuple<double, int>>
    {
        public double Amount;

        public Tuple<double, int> Execute(DistrictState state)
        {
            var CurrrentNextOrderId = state.NextOrderId;
            state.NextOrderId += 1;

            return new Tuple<double, int>(state.Tax, CurrrentNextOrderId);
        }
    }
}