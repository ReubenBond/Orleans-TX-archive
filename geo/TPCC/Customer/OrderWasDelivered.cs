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
        public double Amount { get; set; }

        public bool Execute(CustomerState state)
        {
            state.CustomerInfo.Balance -= Amount;
            state.DeliveryCount++;

            return true;
        }
    }
}