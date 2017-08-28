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
        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;
        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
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