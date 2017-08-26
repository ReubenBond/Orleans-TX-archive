using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable, Immutable]
    public class NewOrder : IComposedOperation<Tuple<bool, string>>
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

        public bool IsTransactional => true;


        /// <summary>
        /// The TPCC new order transaction
        /// </summary>
        public NewOrder(string WarehouseId, string DistrictId, string CustomerId, List<OrderLine> OrderLines, bool AllLocal, int ItemsPerBucket, int Constant)
        {
            this.WarehouseId = WarehouseId;
            this.DistrictId = DistrictId;
            this.CustomerId = CustomerId;
            this.OrderLines = OrderLines;
            this.AllLocal = AllLocal;
            this.ItemsPerBucket = ItemsPerBucket;
        }


        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            //   viii.For each I_ID row in listOfItemGrainIds
            // request info to stock grains and update stock(each in parallel)
            List<Task<Tuple<bool,string, string>>> GetStockInfoTasks = new List<Task<Tuple<bool, string, string>>>();
            foreach (OrderLine OL in OrderLines)
            {
                //2) stockInfo = { S_DATA, D_INFO} = Stock(I_ID).update_stock(I_ID, D_ID, OL_QTTY)    
                GetStockInfoTasks.Add(context.Perform(new StockBucket.UpdateStock()
                {
                    StockBucketId = Support.getBucketForItem(OL.ItemId, ItemsPerBucket, 'S'),
                    ItemId = OL.ItemId,
                    DistrictId = this.DistrictId,
                    Quantity = OL.Quantity
                }));
            }
            await Task.WhenAll(GetStockInfoTasks);
            //check if any of them failed.
            foreach (Task<Tuple<bool, string, string>> Task in GetStockInfoTasks)
            {
                if (Task.IsFaulted)
                {
                    throw Task.Exception;
                }
            }
            
            // request info of items (each in parallel) involved in the order.
            // must be done after getting the information from the stock to correctly update the item's data field.
            List<Task<Tuple<double, string, string, bool>>> GetItemInfoTasks = new List<Task<Tuple<double, string, string, bool>>>();
            int i = 0;

            foreach (OrderLine OrderLine in OrderLines)
            {
                GetItemInfoTasks.Add(context.Perform(new ItemBucket.GetItemInfo()
                {
                    ItemBucketId = Support.getBucketForItem(OrderLine.ItemId, ItemsPerBucket, 'I'),

                    StockData = GetStockInfoTasks[i].Result.Item2,
                    itemId = OrderLine.ItemId
                }));
                i++;
            }
            await Task.WhenAll(GetItemInfoTasks);
            foreach (Task<Tuple<double, string, string, bool>> Task in GetItemInfoTasks)
            {
                if (Task.IsFaulted)
                {
                    throw Task.Exception;
                }
            }

            // start creating the order.
            double TotalOrderAmount = 0; // this will be the sum of the items price * quantity in an order line.
            //create orderlines in the new order.
            for (i = 0; i < OrderLines.Count; i++)
            {
                OrderLines[i].Amount = GetItemInfoTasks[i].Result.Item1 * OrderLines[i].Quantity; 
                OrderLines[i].DistrictInfo = GetStockInfoTasks[i].Result.Item3; 
                TotalOrderAmount += OrderLines[i].Amount;
            }
            // Now we need the warehouse tax info, the district warehouse info and the customer's info to be added to the order.
            // so far, this is done at this stage to hold locks for the minimum possible time at the districts and warehouses.

            // First, send request to get the next order Id from the district and update it (async).
            Task<Tuple<bool, double, string>> DistrictTaxAndOrderTask = context.Perform(new District.AddNewOrder()
            {
                DistrictId = DistrictId,
            });

            // Second, send the request to get the tax information fom the warehouse (in parallel and after sending to the district
            // as we expect the warehouse to be more contended.
            Task<double> GetWarehouseTaxValue = context.Perform(new Warehouse.GetTaxValue()
            {
                WarehouseId = WarehouseId
            });

            // await the result of the next order id, to update it at the customer.
            var DistrictTaxAndOrder = await DistrictTaxAndOrderTask;
            if (DistrictTaxAndOrderTask.IsFaulted)
            {
                throw DistrictTaxAndOrderTask.Exception;
            }

            double DistrictTax = DistrictTaxAndOrder.Item2;
            string NewOrderId = DistrictTaxAndOrder.Item3;

            // get the customer info, and update its latest order id to be the order id we are creating.
            Tuple<double, String, string> CustomerOrderInfo = await context.Perform(new Customer.SetLatestOrderIdAndGetInfo()
            {
                CustomerId = CustomerId,
                NewOrderId = NewOrderId
            });

            // await the warehouse tax task.
            double WarehouseTax = await GetWarehouseTaxValue;
            if (GetWarehouseTaxValue.IsFaulted)
                throw GetWarehouseTaxValue.Exception;

            //compute the total amount of the order by using the tax info we got from warehouses and district.
            TotalOrderAmount = TotalOrderAmount * (1-CustomerOrderInfo.Item1) * (1 +WarehouseTax + DistrictTax);

            // store the new order with all the information.
            var CurrentTask = context.Perform(new Order.Create()
            {
                OrderId = NewOrderId,
                DistrictId = DistrictId,
                CustomerId = CustomerId,
                AllLocal = AllLocal,
                OrderLines = OrderLines,
                TotalAmount = TotalOrderAmount
            });
            await CurrentTask;
            if (CurrentTask.IsFaulted)
            {
                throw CurrentTask.Exception;
            }
            // finish returning the new order id.
            return new Tuple<bool, string>(true, $"NEW ORDER transaction created correctly order no. {NewOrderId}");
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}