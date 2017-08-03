using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Warehouse
{
    [Serializable]
    public class NewPayment : WarehouseOperation, IMixedOperation<WarehouseState, bool>
    {
        public double Amount { get; set; }

        public bool Execute(WarehouseState state)
        {
            state.YTD += Amount;

            return true;
        }
    }
}