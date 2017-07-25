using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class AddNewOrder : DistrictOperation, IMixedOperation<DistrictState, bool>
    {
        public Guid OrderId;

        public bool Execute(DistrictState state)
        {
            state.NewOrders.Add(OrderId);

            return true;
        }
    }
}