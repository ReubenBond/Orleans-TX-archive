using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class Delivery : IComposedOperation<Tuple<bool, string>>
    {
        public string WarehouseId { get; set; }
        public string CarrierId { get; set; }
        public DateTime DeliveryDateTime { get; set; }
        public int NumberOfDistricts { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            List<Task<string>> GetOrderIdTasks = new List<Task<string>>();
            List<Task<Tuple<bool,string>>> ProcessOrderTasks = new List<Task<Tuple<bool, string>>>();
            string deliveredOrders = "";
            string noPendingOrder = "";

            for (int districtNumber = 0; districtNumber < NumberOfDistricts; districtNumber++)
            {

                var DistrictId = Support.createDistrictId(districtNumber, WarehouseId);
                GetOrderIdTasks.Add(context.Perform(new District.GetOldestNewOrder()
                {
                    DistrictId = DistrictId
                }));
            }
            await Task.WhenAll(GetOrderIdTasks);
            foreach (Task<string> Task in GetOrderIdTasks) {
                if (Task.IsFaulted)
                    throw Task.Exception; // abort the transaction.

                if (Task.Result == null)
                {
                    noPendingOrder += ($"NoOrders, " + Task.Result);
                    continue;
                }
                deliveredOrders += (", " + Task.Result);

                ProcessOrderTasks.Add(context.Perform(new Order.ProcessOrder()
                {
                    OrderId = Task.Result,
                    DeliveryDateTime = DeliveryDateTime,
                    CarrierId = CarrierId,
                }));
            }
            await Task.WhenAll(ProcessOrderTasks);
            foreach (Task<Tuple<bool, string>> Task in ProcessOrderTasks)
            {
                if (Task.IsFaulted)
                {
                    throw Task.Exception;
                }
            }
            return new Tuple<bool, string>(true, $"Delivery of orders succesfull : {deliveredOrders}! \n No orders to deliver for districts: {noPendingOrder}");
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}