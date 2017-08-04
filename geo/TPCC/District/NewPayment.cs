using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class NewPayment : DistrictOperation, IMixedOperation<DistrictState, bool>
    {
        public double Amount { get; set; }

        public bool Execute(DistrictState state)
        {
            state.YTD += Amount;

            return true;
        }
    }
}