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
    public class NewPayment : WarehouseOperation, IUpdateOperation<WarehouseState, Tuple<string, string, string, string, string, string>>
    {
        public double Amount { get; set; }
        public Tuple<string, string, string, string, string, string> Execute(WarehouseState state)
        {
            state.YTD += Amount;
            return new Tuple<string, string, string, string, string, string>(state.Name, state.Street1, state.Street2, state.City, state.State, state.Zip);
        }
    }
}