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
            try
            {
                // CREATE THE NEW ORDER'S ID
                string NewOrderId = Support.createOrderId(DistrictId, state.NextOrderId);
                state.NextOrderId++;
                state.NewOrders.Add(NewOrderId);
                return new Tuple<bool, double, string>(true, state.Tax, NewOrderId);
            }
            catch (Exception e)
            {
                return new Tuple<bool, double, string>(false, 0,  e.StackTrace);
            }
        }
    }
}