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
    public class SetLatestOrderIdAndGetInfo : CustomerOperation, IMixedOperation<CustomerState, Tuple<double, String, string>>
    {
        public string NewOrderId { get; set; }

        public Tuple<double, String, string> Execute(CustomerState state)
        {
            state.LatestOrderId = NewOrderId;
            return new Tuple<double, String, string>(state.CustomerInfo.Discount, state.CustomerInfo.LastName, state.CustomerInfo.Credit);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}