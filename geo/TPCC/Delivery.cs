using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{
    [Serializable]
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
            string deliveredOrders = "";
            string noPendingOrder = "";
            for (int districtNumber=0; districtNumber < NumberOfDistricts; districtNumber++)
            {
                //GetItemInfoTasks.Add(context.Perform(new ItemBucket.GetItemInfo()
                var DistrictId = Support.createDistrictId(districtNumber, WarehouseId);
                string OrderIdToDeliver = await context.Perform(new District.GetOldestNewOrder()
                {
                    DistrictId = DistrictId
                });
                if (OrderIdToDeliver == null)
                {
                    noPendingOrder += (", " + OrderIdToDeliver + ": " + DistrictId);
                    continue;
                }
                deliveredOrders += (", " + OrderIdToDeliver);
                Tuple<bool, string> DeliveryOrderOp = await context.Perform(new Order.ProcessOrder()
                {
                    OrderId = OrderIdToDeliver,
                    DeliveryDateTime = DeliveryDateTime,
                    CarrierId = CarrierId,
                });
                if (!DeliveryOrderOp.Item1)
                    return new Tuple<bool, string>(false, $"Delivery of order fail when running Order.ProcessOrder if order:{OrderIdToDeliver}  \nexception was: {DeliveryOrderOp.Item2}");

            }
            return new Tuple<bool, string>(true, $"Delivery of orders succesfull : {deliveredOrders}! \n No orders to deliver for districts: {noPendingOrder}");
        }
    }
}