using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class GetOldestNewOrder : DistrictOperation, IMixedOperation<DistrictState, string>
    {
        public string Execute(DistrictState state)
        {
            if (state.NewOrders.Count == 0)
                return null;
            else
            {
                string orderid = state.NewOrders[0];
                state.NewOrders.RemoveAt(0);
                return orderid;
            }
        }
    }
}