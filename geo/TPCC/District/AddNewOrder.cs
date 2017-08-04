using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.District
{
    [Serializable]
    public class AddNewOrder : DistrictOperation, IMixedOperation<DistrictState, Tuple<bool, string>>
    {
        public string OrderId { get; set; }

        public Tuple<bool, string> Execute(DistrictState state)
        {
            try
            {
                state.NewOrders.Add(OrderId);
                return new Tuple<bool, string>(true, "Ok.");
            }
            catch(Exception e)
            {
                return new Tuple<bool, string>(false, e.StackTrace);
            }
        }
    }
}