using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    [Serializable, Immutable]
    public class NewPayment : WarehouseOperation, IMixedOperation<WarehouseState, Tuple<bool, string, string, string, string, string, string>>
    {
        public double Amount { get; set; }
        public Tuple<bool, string, string, string, string, string, string> Execute(WarehouseState state)
        {
            state.YTD += Amount;
            return new Tuple<bool, string, string, string, string, string, string>(true, state.Name, state.Street1, state.Street2, state.City, state.State, state.Zip);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}