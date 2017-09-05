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

    public class Delivery : IComposedOperation<List<Delivery.DeliveredOrder>>
    {
        public string WarehouseId { get; set; }
        public string CarrierId { get; set; }
        public DateTime DeliveryDateTime { get; set; }
        public int NumberOfDistricts { get; set; }
        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Serializable;


        [Serializable]
        public struct DeliveredOrder
        {
            public int DistrictNumber;

            public string OrderId;
        }

        public async Task<List<Delivery.DeliveredOrder>> Execute(IContext context)
        {
            var response = new List<DeliveredOrder>();

            var GetOrderIdTasks = new Task<string>[NumberOfDistricts];
            for (int districtNumber = 0; districtNumber < NumberOfDistricts; districtNumber++)
            {
                var DistrictId = Support.createDistrictId(districtNumber, WarehouseId);

                // get and remove the oldest order from the list of new orders at the district.
                GetOrderIdTasks[districtNumber] = context.Perform(new DistrictNewOrderQueue.DequeueNewOrder()
                {
                    NewDistrictOrderQueueId = Support.DistrictQueue(DistrictId)
                });
                if (AvoidDeadlocks)
                    await GetOrderIdTasks[districtNumber];
            }
            await Task.WhenAll(GetOrderIdTasks);

            var ProcessOrderTasks = new Task[NumberOfDistricts];
            for (int districtNumber = 0; districtNumber < NumberOfDistricts; districtNumber++)
            {
                var orderId = GetOrderIdTasks[districtNumber].Result;

                if (orderId != null)
                {
                    var DistrictId = Support.createDistrictId(districtNumber, WarehouseId);

                    ProcessOrderTasks[districtNumber] = context.Perform(new Order.ProcessOrder()
                    {
                        warehouseId = WarehouseId,
                        OrderId = orderId,
                        DeliveryDateTime = DeliveryDateTime,
                        CarrierId = CarrierId,
                    });
                    if (AvoidDeadlocks)
                        await ProcessOrderTasks[districtNumber];

                    response.Add(new DeliveredOrder()
                    {
                        DistrictNumber = districtNumber,
                        OrderId = orderId
                    });
                }
                else
                {
                    ProcessOrderTasks[districtNumber] = Task.CompletedTask;
                }
            }

            await Task.WhenAll(ProcessOrderTasks);

            return response;
        }
    }
}