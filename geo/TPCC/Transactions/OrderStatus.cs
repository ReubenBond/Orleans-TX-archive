using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class OrderStatus : IComposedOperation<OrderStatus.Response>
    {
        // get, for a given customer, the status of her latest order.
        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public string CustomerId { get; set; }
        public bool ByLastName { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Serializable;

        [Serializable]
        public struct Response
        {
            public string CustomerId;

            public string CustomerFirstName;

            public string CustomerMiddleName;

            public string CustomerLastName;

            public double CustomerBalance;

            public OrderState LatestOrder;
        }

        public async Task<Response> Execute(IContext context)
        {
            var customerId = CustomerId;

            if (ByLastName) // the passed customer id is of the form W00-D0-lastname
            {
                Tuple<string, string> ListIdAndLastName = Support.getCustomerListAndLastName(CustomerId);
                var lookupResult = await context.Perform(new CustomerList.GetCustomerIdFromLastName
                {
                    CustomerListId = ListIdAndLastName.Item1,
                    LastName = ListIdAndLastName.Item2
                });

                if (lookupResult == null)
                {
                    // the lastname does not exist: frequent when few customers,
                    // just use the input customer ID.
                }
                else
                {
                    customerId = lookupResult;
                }
            }

            var customerInfo = await context.Perform(new Customer.GetInfo()
            {
                CustomerId = customerId,
            });

            var OrderState = await context.Perform(new Order.GetInfo()
            {
                OrderId = customerInfo.LatestOrderId
            });


            return new Response()
            {
                CustomerId = customerId,
                CustomerFirstName = customerInfo.CustomerFirstName,
                CustomerMiddleName = customerInfo.CustomerMiddleName,
                CustomerLastName = customerInfo.CustomerLastName,
                CustomerBalance = customerInfo.CustomerBalance,
                LatestOrder = OrderState
            };
        }
    }
}