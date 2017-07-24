using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class OrderWasDelivered : CustomerOperation, IMixedOperation<CustomerState, bool>
    {
        public double Amount;

        public bool Execute(CustomerState state)
        {
            state.Balance -= Amount;
            state.DeliveryCount++;

            return true;
        }
    }
}