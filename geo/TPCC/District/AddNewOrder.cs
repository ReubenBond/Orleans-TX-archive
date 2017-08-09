using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class AddNewOrder : DistrictOperation, IMixedOperation<DistrictState, Tuple<bool, double, string>>
    {
        public string CustomerId { get; set; }
        public Tuple<bool, double, string> Execute(DistrictState state)
        {
            try
            {
                // CREATE THE NEW ORDER'S ID
                string NewOrderId = Support.createOrderId(CustomerId, state.NextOrderId);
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