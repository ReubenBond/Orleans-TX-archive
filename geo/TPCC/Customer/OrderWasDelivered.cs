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
    public class OrderWasDelivered : CustomerOperation, IUpdateValueOperation<CustomerState>
    {
        public double Amount { get; set; }

        public void Execute(CustomerState state, out CustomerState newState)
        {
            var updatedInfo = state.CustomerInfo;
            updatedInfo.Balance -= Amount;

            newState = new CustomerState()
            {
                YTDPayments = state.YTDPayments,
                PaymentCount = state.PaymentCount,
                CustomerInfo = updatedInfo,
                Data = state.Data,
                DeliveryCount = state.DeliveryCount + 1,
                LatestOrderId = state.LatestOrderId,
            };
        }
    }
}