using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class GetOrderInfo : CustomerOperation, IReadOperation<CustomerState, Tuple<double, String, string, string>>
    {
        public Tuple<double, String, string, string> Execute(CustomerState state)
        {
            return new Tuple<double, String, string, string>(state.Discount, state.LastName, state.Credit, state.LatestOrderId);
        }
    }
}