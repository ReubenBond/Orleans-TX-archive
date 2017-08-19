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
    public class AddNewOrder : DistrictOperation, IMixedOperation<DistrictState, Tuple<bool, double, string>>
    {
        public Tuple<bool, double, string> Execute(DistrictState state)
        {
            // CREATE THE NEW ORDER'S ID
            string NewOrderId = Support.createOrderId(DistrictId, state.NextOrderId);
            state.NextOrderId++;
            state.NewOrders.Add(NewOrderId);
            return new Tuple<bool, double, string>(true, state.Tax, NewOrderId);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }

}