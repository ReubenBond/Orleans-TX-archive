using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class GetOrderInfo : CustomerOperation, IMixedOperation<CustomerState, Tuple<double, String, double>>
    {
        public Tuple<double, String, double> Execute(CustomerState state)
        {
            return new Tuple<double, String, double>(state.Discount, state.LastName, state.Credit);
        }
    }
}