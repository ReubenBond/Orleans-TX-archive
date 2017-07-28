using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class GetOrderInfo : CustomerOperation, IReadOperation<CustomerState, Tuple<double, String, double, string>>
    {
        public Tuple<double, String, double, string> Execute(CustomerState state)
        {
            return new Tuple<double, String, double, string>(state.Discount, state.LastName, state.Credit, state.LatestOrderId);
        }
    }
}