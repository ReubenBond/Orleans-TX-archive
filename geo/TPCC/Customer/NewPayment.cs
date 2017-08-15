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
    public class NewPayment : CustomerOperation, IMixedOperation<CustomerState, Tuple<bool, CustomerInfo, string>>
    {
        public double Amount { get; set; }

        public Tuple<bool, CustomerInfo, string> Execute(CustomerState state)
        {
            try
            {
                state.YTDPayments += Amount;
                state.CustomerInfo.Balance -= Amount;
                state.PaymentCount++;

                string dataToReturn;

                if (state.CustomerInfo.Credit == "BC")
                {
                    string updatedData;
                    updatedData = this.CustomerId + this.CustomerId //simulating the district and warehouse 
                        + Amount.ToString() + state.Data;
                    if (updatedData.Length > Support.maxCustomerDataLength)
                        state.Data = updatedData.Substring(0, Support.maxCustomerDataLength);
                    else
                        state.Data = updatedData;

                    dataToReturn = state.Data;
                }
                else
                    dataToReturn = "";
                return new Tuple<bool, CustomerInfo, string>(true, state.CustomerInfo, dataToReturn);
            }
            catch (Exception e)
            {
                return new Tuple<bool, CustomerInfo, string>(false, state.CustomerInfo, e.ToString());
            }
        }
    }
}