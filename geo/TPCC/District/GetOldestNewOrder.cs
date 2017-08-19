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

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}