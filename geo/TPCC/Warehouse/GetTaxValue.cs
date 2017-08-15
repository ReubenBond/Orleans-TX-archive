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
    public class GetTaxValue : WarehouseOperation, IReadOperation<WarehouseState, double>
    {
        public double Execute(WarehouseState state)
        {
            return state.Tax;
        }
    }
}