using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations.Customer
{
    [Serializable]
    public class NewPayment : CustomerOperation, IMixedOperation<CustomerState, bool>
    {
        public double Amount { get; set; }

        public bool Execute(CustomerState state)
        {
            state.YTDPayments += Amount;
            state.Balance -= Amount;
            state.PaymentCount++;

            return true;
        }
    }
}