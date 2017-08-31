using GeoBenchmarks.Operations;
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
    public class OrderStatus : IComposedOperation<Tuple<bool, string>>
    {
        // get, for a given customer, the status of her latest order.
        public string CustomerId { get; set; }
        public bool ByLastName { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Serializable;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {

            if (ByLastName) // the passed customer id is of the form W00-D0-lastname
            {
                Tuple<string, string> ListIdAndLastName = Support.getCustomerListAndLastName(CustomerId);
                try
                {
                    CustomerId = await context.Perform(new Customer.GetCustomerIdFromLastName
                    {
                        CustomerListId = ListIdAndLastName.Item1,
                        LastName = ListIdAndLastName.Item2
                    });
                }
                catch (KeyNotFoundException)
                { // the lastname does not exist: frequent when few customers.
                  // just use the input customer ID.
                    CustomerId = CustomerId;
                }
            }

            string orderId = "";
            Tuple<double, string, string, string, string> CustomerInfo = await context.Perform(new Customer.GetInfo()
            {
                CustomerId = CustomerId,
            });
            orderId = CustomerInfo.Item5;
            Tuple<string, OrderState> OrderState = await context.Perform(new Order.GetInfo()
            {
                OrderId = orderId
            });
            return new Tuple<bool, string>(true, $"OrderStatus correctly finished for order: {OrderState.Item1}");
        }
    }
}