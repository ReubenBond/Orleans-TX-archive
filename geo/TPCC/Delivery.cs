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

    // this transaction processes as delivered one (the oldest unprocessed) order per district.
    // at each district, there is a list of new unprocessed orders. 
    // the transaction gets and removes that order from that list, accesses the order and marks it as delivered.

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
            List<Task<Tuple<bool, string>>> GetOrderIdTasks = new List<Task<Tuple<bool, string>>>();
            List<Task> ProcessOrderTasks = new List<Task>();
            string deliveredOrders = ""; // this will be returned, the orderids of orders correctly processed.
            string noPendingOrder = "No orders to process in districts: "; // if there are no orders at a given district, its id will be returned.
            bool AllDistrictsDelivered = true;

            for (int districtNumber = 0; districtNumber < NumberOfDistricts; districtNumber++)
            {

                var DistrictId = Support.createDistrictId(districtNumber, WarehouseId);
                // get and remove the oldest order from the list of new orders at the district.
                GetOrderIdTasks.Add(context.Perform(new DistrictNewOrderQueue.DequeueNewOrder()
                {
                    NewDistrictOrderQueueId = Support.DistrictQueue(DistrictId)
                }));
            }
            await Task.WhenAll(GetOrderIdTasks);

            foreach (Task<Tuple<bool, string>> Task in GetOrderIdTasks) {
                if (Task.Result.Item1 == false) // there was no order to process in the district.
                {
                    noPendingOrder += (Task.Result.Item2 + " ");
                    AllDistrictsDelivered = false;
                    continue;
                }
                deliveredOrders += (", " + Task.Result);
                // access each order and mark their order lines as delivered.
                ProcessOrderTasks.Add(context.Perform(new Order.ProcessOrder()
                {
                    warehouseId = WarehouseId,
                    OrderId = Task.Result.Item2,
                    DeliveryDateTime = DeliveryDateTime,
                    CarrierId = CarrierId,
                }));
            }
            await Task.WhenAll(ProcessOrderTasks);
            return new Tuple<bool, string>(AllDistrictsDelivered, $"Delivery of orders succesfull : {deliveredOrders}! \n No orders to deliver for districts: {noPendingOrder}");
        }
    }
}