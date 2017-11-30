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
    public class NewPayment : CustomerOperation, IUpdateValueOperation<CustomerState, Tuple<CustomerInfo, string>>
    {
        public double Amount { get; set; }

        public Tuple<CustomerInfo, string> Execute(CustomerState state, out CustomerState newState)
        {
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

            var updatedInfo = state.CustomerInfo;
            updatedInfo.Balance -= Amount;

            newState = new CustomerState()
            {
                YTDPayments = state.YTDPayments + Amount,
                PaymentCount = state.PaymentCount + 1,
                CustomerInfo = updatedInfo,
                Data = state.Data,
                DeliveryCount = state.DeliveryCount,
                LatestOrderId = state.LatestOrderId,
            };

            return new Tuple<CustomerInfo, string>(updatedInfo, dataToReturn);
        }
    }
}