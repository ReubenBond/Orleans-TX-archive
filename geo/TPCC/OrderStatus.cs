using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable]
    public class OrderStatus : IComposedOperation<Tuple<bool, string>>
    {
        public string CustomerId { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            try
            {
                Tuple<double, string, string, string, string> CustomerInfo = await context.Perform(new Customer.GetInfo()
                {
                    CustomerId = CustomerId,
                });

                OrderState OrderState = await context.Perform(new Order.GetInfo()
                {
                    OrderId = CustomerInfo.Item4,
                });

                return new Tuple<bool, string>(true, OrderState.ToString());
            }
            catch (Exception e)
            {
                return new Tuple<bool, string>(false, $"OrderStatus for client {CustomerId} Failed while trying to execute Order.Create, \nexception was:\n {e.ToString()}"); ;
            }
        }
    }
}