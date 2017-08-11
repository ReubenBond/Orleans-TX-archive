using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class GetNextOrderId : DistrictOperation, IReadOperation<DistrictState, int>
    {
        public int Execute(DistrictState state)
        {
            return state.NextOrderId;
        }
    }
}