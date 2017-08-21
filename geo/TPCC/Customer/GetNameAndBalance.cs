using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable, Immutable]
    public class GetInfo : CustomerOperation, IReadOperation<CustomerState, Tuple<double, string, string, string, string>>
    {
        public Tuple<double, string, string, string, string> Execute(CustomerState state)
        {
            return new Tuple<double, string, string, string, string>(state.CustomerInfo.Balance, state.CustomerInfo.LastName, state.CustomerInfo.MiddleName, state.CustomerInfo.FirstName, state.LatestOrderId);
        }
    }
}