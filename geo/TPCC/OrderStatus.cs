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
        public string CustomerId { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            string orderId = "";
            Task<Tuple<double, string, string, string, string>> CustomerInfoTask = context.Perform(new Customer.GetInfo()
            {
                CustomerId = CustomerId,
            });
            Tuple<double, string, string, string, string> CustomerInfo = await CustomerInfoTask;
            if (CustomerInfoTask.IsFaulted)
                throw CustomerInfoTask.Exception;

            orderId = CustomerInfo.Item5;
            Task<Tuple<string, OrderState>> OrderStateTask = context.Perform(new Order.GetInfo()
            {
                OrderId = orderId
            });
            Tuple<string, OrderState> OrderState = await OrderStateTask;
            if (OrderStateTask.IsFaulted)
                throw OrderStateTask.Exception;

            return new Tuple<bool, string>(true, OrderState.Item1);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}