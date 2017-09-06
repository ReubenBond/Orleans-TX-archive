using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class NewOrderException : Exception
    {
        public NewOrderException() : base() { }

        public override string Message => "NewOrder transaction failed due to 1% simulated abort rate. Make sure to roll back your state!";

#if !NETSTANDARD
        public NewOrderException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    [Serializable, Immutable]
    public class NewOrder : IComposedOperation<NewOrder.Response>
    {
        /// <summary>
        /// Warehouse identifier; constant per client.
        /// </summary>
        public string WarehouseId { get; set; }

        /// <summary>
        /// District identifier; uniformly at random from 1 - 10.
        /// </summary>
        public string DistrictId { get; set; }

        /// <summary>
        /// Non-uniformly selected customer identifier.
        /// </summary>
        public string CustomerId { get; set; }

        /// <summary>
        /// Order lines; uniformly random between 5 - 15.
        /// </summary>
        public List<OrderLine> OrderLines { get; set; }

        /// <summary>
        /// Can all of the items be serviced by the local warehouse?
        /// </summary>
        public bool AllLocal { get; set; }

        /// <summary>
        /// Number of stock buckets for this bench
        /// </summary>
        public int ItemsPerBucket { get; set; }

        /// <summary>
        /// The transaction must abort 1% of the times according to the TPC=C spec.
        /// </summary>
        public bool MustAbort { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Serializable;


        public bool AvoidDeadlocks { get; set; }

        /// <summary>
        /// The TPCC new order transaction
        /// </summary>
        public NewOrder(string WarehouseId, string DistrictId, string CustomerId, List<OrderLine> OrderLines, bool AllLocal, int ItemsPerBucket, int Constant, bool mustAbort, bool avoidDeadlocks)
        {
            this.WarehouseId = WarehouseId;
            this.DistrictId = DistrictId;
            this.CustomerId = CustomerId;
            this.OrderLines = OrderLines;
            this.AllLocal = AllLocal;
            this.ItemsPerBucket = ItemsPerBucket;
            this.MustAbort = mustAbort;
            this.AllLocal = AllLocal;
            this.AvoidDeadlocks = avoidDeadlocks;
        }

        [Serializable]
        public struct Response
        {
            public double WarehouseTax;
            public double DistrictTax;
            public string OrderId;
            public double CustomerDiscount;
            public string CustomerLastName;
            public string CustomerCredit;
        }

        public async Task<Response> Execute(IContext context)
        {
            // request info to stock grains and update stock(each in parallel)
            var GetStockInfoTasks = new Task<StockBucket.UpdateStock.Response>[OrderLines.Count];
            for (int i = 0; i < OrderLines.Count; i++)
            {
                var OL = OrderLines[i];
                //2) stockInfo = { S_DATA, D_INFO} = Stock(I_ID).update_stock(I_ID, D_ID, OL_QTTY)    
                GetStockInfoTasks[i] = context.Perform(new StockBucket.UpdateStock()
                {
                    StockBucketId = Support.getStockBucket(OL.ItemId, ItemsPerBucket, WarehouseId),
                    ItemId = OL.ItemId,
                    DistrictId = this.DistrictId,
                    Quantity = OL.Quantity
                });
                if (AvoidDeadlocks)
                    await GetStockInfoTasks[i];
            }
            await Task.WhenAll(GetStockInfoTasks);

            // request info of items (each in parallel) involved in the order.
            // must be done after getting the information from the stock to correctly update the item's data field.
            var GetItemInfoTasks = new Task<ItemBucket.GetAndUpdateItemInfo.Response>[OrderLines.Count];
            for (int i = 0; i < OrderLines.Count; i++)
            {
                GetItemInfoTasks[i] = context.Perform(new ItemBucket.GetAndUpdateItemInfo()
                {
                    ItemId = OrderLines[i].ItemId,
                    ItemBucketId = Support.getItemBucket(OrderLines[i].ItemId, ItemsPerBucket),
                    StockData = GetStockInfoTasks[i].Result.StockData,
                });
                if (AvoidDeadlocks)
                    await GetItemInfoTasks[i];
            }
            await Task.WhenAll(GetItemInfoTasks);

            // start creating the order.
            double TotalOrderAmount = 0; // this will be the sum of the items price * quantity in an order line.
            //create orderlines in the new order.
            for (int i = 0; i < OrderLines.Count; i++)
            {
                OrderLines[i].Amount = GetItemInfoTasks[i].Result.ItemPrice * OrderLines[i].Quantity;
                OrderLines[i].DistrictInfo = GetStockInfoTasks[i].Result.DistrictInfo;
                TotalOrderAmount += OrderLines[i].Amount;
            }
            // Now we need the warehouse tax info, the district warehouse info and the customer's info to be added to the order.
            // so far, this is done at this stage to hold locks for the minimum possible time at the districts and warehouses.
            // First, send request to get the next order Id from the district and update it (async).
            var DistrictTaxAndOrderTask = context.Perform(new District.GetTaxAndGetSetNextOrderId()
            {
                DistrictId = DistrictId,
            });

            if (AvoidDeadlocks)
                await DistrictTaxAndOrderTask;

            // Second, send the request to get the tax information fom the warehouse (in parallel and after sending to the district
            // as we expect the warehouse to be more contended.
            Task<double> WarehouseTaxTask = context.Perform(new Warehouse.GetTaxValue()
            {
                WarehouseId = WarehouseId
            });

            if (AvoidDeadlocks)
                await WarehouseTaxTask;

            // await the result of the next order id, to update it at the customer.
            var DistrictTaxAndOrder = await DistrictTaxAndOrderTask;

            // get the customer info, and update its latest order id to be the order id we are creating.
            var CustomerOrderInfo = await context.Perform(new Customer.SetLatestOrderIdAndGetInfo()
            {
                CustomerId = CustomerId,
                NewOrderId = DistrictTaxAndOrder.NewOrderId
            });

            // await the warehouse tax task.
            double WarehouseTax = await WarehouseTaxTask;

            //compute the total amount of the order by using the tax info we got from warehouses and district.
            TotalOrderAmount = TotalOrderAmount
                * (1 - CustomerOrderInfo.CustomerDiscount)
                * (1 + WarehouseTax + DistrictTaxAndOrder.DistrictTax);

            // store the new order with all the information.
            await context.Perform(new Order.Create()
            {
                OrderId = DistrictTaxAndOrder.NewOrderId,
                DistrictId = DistrictId,
                CustomerId = CustomerId,
                AllLocal = AllLocal,
                OrderLines = OrderLines,
                TotalAmount = TotalOrderAmount
            });

            //once we know the order is stored, update the order list and the new order queue per district
            var enqueueOrderTask = context.Perform(new DistrictNewOrderQueue.EnqueueNewOrder()
            {
                NewDistrictOrderQueueId = Support.DistrictQueue(DistrictId),
                NewOrderId = DistrictTaxAndOrder.NewOrderId
            });

            if (AvoidDeadlocks)
                await enqueueOrderTask;

            var listOrderTask = context.Perform(new DistrictOrderList.AddOrder
            {
                DistrictOrderListId = Support.DistrictOrderList(DistrictId),
                OrderId = DistrictTaxAndOrder.NewOrderId
            });

            await enqueueOrderTask;
            await listOrderTask;

            // 1% of the transactions abort due to input errors by the user
            if (this.MustAbort)
                throw new NewOrderException();

            // finish returning the new order id.
            return new Response()
            {
                OrderId = DistrictTaxAndOrder.NewOrderId,
                CustomerLastName = CustomerOrderInfo.CustomerLastName,
                CustomerCredit = CustomerOrderInfo.CustomerCredit,
                CustomerDiscount = CustomerOrderInfo.CustomerDiscount,
                WarehouseTax = WarehouseTax,
                DistrictTax = DistrictTaxAndOrder.DistrictTax,
            };

        }
    }
}