using GeoBenchmarks.Common;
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

    /// <summary>
    /// Create Orders following spec 4.3.3.1
    /// </summary>
    public class InitOrders : IComposedOperation<int>
    {
        public string WarehouseId { get; set; }
        public int DistrictNumber { get; set; }

        public int Parallelism { get; set; }

        public Parameters Parameters { get; set; }


        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<int> Execute(IContext context)
        {
            var DistrictId = WarehouseId + "-D" + DistrictNumber.ToString();

            Random localrandom = new Random(Parameters.RandomSeed ^ DistrictNumber ^ WarehouseId.GetHashCode() + 2947);

            var OrderTasks = new ThrottledTaskList<Task<Operations.Customer.SetLatestOrderIdAndGetInfo.Response>>(Parallelism);

            for (int orderNumber = 0; orderNumber < Parameters.CustomersPerDistrict; orderNumber++)
            {
                var CustomerId = Support.createCustomerId(Parameters.CustomersPerDistrict - 1 - orderNumber, DistrictId);
                var NewOrderId = Support.createOrderId(DistrictId, orderNumber);
                DateTime NewOrderDateTime = DateTime.Now;
                Tuple<List<OrderLine>, bool> OrderLines = OrderUtils.CreateOrderLines(orderNumber, localrandom, Parameters.IsDebugTest, Parameters.NumberOfItems, true, WarehouseId, DistrictId, CustomerId, NewOrderDateTime, Parameters.NumberOfWarehouses, false, Parameters.RandomSeed);
                var TotalOrderAmount = 0.00;
                foreach (OrderLine orderLine in OrderLines.Item1)
                    TotalOrderAmount += orderLine.Amount;

                string CarrierId = null;
                if (orderNumber >= Parameters.CustomersPerDistrict * 7 / 10)
                    CarrierId = localrandom.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0');

                //tracer?.Trace($"Populating new order " +
                //        $"with OrderId {NewOrderId}," +
                //        $"DistrictId {DistrictId}," +
                //        $"CustomerId {CustomerId}," +
                //        $".");
                //foreach (OrderLine o in OrderLines)
                //{
                //    tracer?.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, Amount {o.Amount} SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                //}

                await OrderTasks.AddAsync(async () =>
                {
                    await context.Perform(
                        new Operations.Order.Create()
                        {
                            OrderId = NewOrderId,
                            DistrictId = DistrictId,
                            CustomerId = CustomerId,
                            AllLocal = true,
                            OrderLines = OrderLines.Item1,
                            TotalAmount = TotalOrderAmount,
                            CarrierId = CarrierId
                        });

                    // update the customer's latest order id, needed by the order-status transaction.
                    return await context.Perform(
                        new Operations.Customer.SetLatestOrderIdAndGetInfo()
                        {
                            NewOrderId = NewOrderId,
                            CustomerId = CustomerId
                        });
                });

            }

            await Task.WhenAll(OrderTasks);

            //foreach (var Task in OrderTasks)
            //{
            //    if (Task.IsFaulted)
            //    {
            //        context.Trace($"Error while creating orders / adding orders to districts: {Task.Exception}");
            //        return false;
            //    }
            //    else
            //        tracer?.Trace($"Updated Customer's new order status for customer:  {Task.Result.CustomerLastName}");
            //}

            return 2 * OrderTasks.Count;
        }
    }
}