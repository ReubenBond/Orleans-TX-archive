using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    [Serializable]
    public class GetTaxValue : WarehouseOperation, IMixedOperation<WarehouseState, double>
    {
        public double Execute(WarehouseState state)
        {
            return state.Tax;
        }
    }
}