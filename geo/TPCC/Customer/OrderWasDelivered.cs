using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class OrderWasDelivered : CustomerOperation, IStorageOperation<CustomerState>
    {
        public double Amount { get; set; }

        public void Execute(CustomerState state)
        {
            state.CustomerInfo.Balance -= Amount;
            state.DeliveryCount++;
        }
    }
}