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

        public bool IsTransactional { get; set; }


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
                if (!Task.Result.Item1)
                {
                    return new Tuple<bool, string>(false, $"Failed while trying to execute UpdateStock, exception was: {Task.Result.Item2}");
                }
            }
            
            // request info to item grain (each in parallel)
            List<Task<Tuple<double, string, string, bool>>> GetItemInfoTasks = new List<Task<Tuple<double, string, string, bool>>>();
            int i = 0;

            // Create the order lines of the order.
            foreach (OrderLine OrderLine in OrderLines)
            {
                //1) itemInfo { itemName, itemData, stockData, itemPrice, districtInfo} = Item(I_ID).get_info(I_ID)
                // the following happens witin the call to getItemInfo, by passing it the Stock Data got before.
                //4) If I_DATA and S_DATA contain "Original"
                //      a) Item.updateBrandInfo(true)
                //   Else
                //       a) Item.updateBrandInfo(false)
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
                if (!Task.Result.Item4)
                {
                    return new Tuple<bool, string>(false, $"Failed while trying to execute GetItemInfoTasks, exception was: {Task.Result.Item3}");
                }
            }

            double TotalOrderAmount = 0;
            for (i = 0; i < OrderLines.Count; i++)
            {
                // 3) Amount = itemPrice * OL_QTTY
                OrderLines[i].Amount = GetItemInfoTasks[i].Result.Item1 * OrderLines[i].Quantity;
                // 5) Order.addline(OL_ID, itemInfo + stockInfo) // check spec when implementing on how to update the various fields of the order line.
                OrderLines[i].DistrictInfo = GetStockInfoTasks[i].Result.Item3;
                // 6) TotalAmount += Amount
                TotalOrderAmount += GetItemInfoTasks[i].Result.Item1;
            }

            // Now we need the warehouse tax info, the district warehouse info and the customer's info.
            // First, send request to get the next order Id from the district and update it (async).
            Task<Tuple<bool, double, string>> DistrictTaxAndOrderTask = context.Perform(new District.AddNewOrder()
            {
                DistrictId = DistrictId,
            });

            // Second, send the request to get the tax information fom the warehouse.
            Task<double> GetWarehouseTaxValue = context.Perform(new Warehouse.GetTaxValue()
            {
                WarehouseId = WarehouseId
            });

            // await the result of the next order id, to update it at the customer.
            Tuple<bool, double, string>  DistrictTaxAndOrder = await DistrictTaxAndOrderTask;
            if (!DistrictTaxAndOrder.Item1)
            {
                return new Tuple<bool, string>(false, $"Failed while trying to execute AddNewOrder, exception was: {DistrictTaxAndOrder.Item3}");
            }
            double DistrictTax = DistrictTaxAndOrder.Item2;
            string NewOrderId = DistrictTaxAndOrder.Item3;

            // get the customer info, and update its latest order id.
            Tuple<double, String, string> CustomerOrderInfo = await context.Perform(new Customer.SetLatestOrderIdAndGetInfo()
            {
                CustomerId = CustomerId,
                NewOrderId = NewOrderId
            });

            // await the tax task.
            double WarehouseTax = await GetWarehouseTaxValue;

            //   ix.totalAmount = TotalAmount * (1-C_DISCOUNT) * (1 + W_TAX + D_TAX)
            TotalOrderAmount = TotalOrderAmount * (1-CustomerOrderInfo.Item1) * (1 +WarehouseTax + DistrictTax);
            //   x.Store order.

            // v.O_ID = Order.new(D_ID, C_ID_ O_ALL_LOCAL, ol_cnt).
            // store the new order.
            var CurrentTask = await context.Perform(new Order.Create()
            {
                OrderId = NewOrderId,
                DistrictId = DistrictId,
                CustomerId = CustomerId,
                AllLocal = AllLocal,
                OrderLines = OrderLines,
                TotalAmount = TotalOrderAmount
            });

            if (!CurrentTask.Item1)
            {
                return new Tuple<bool, string>(false, $"New Order Failed while trying to execute Order.Create, \nexception was: {CurrentTask.Item2}");
            }

            return new Tuple<bool, string>(true, CurrentTask.Item2);
        }
    }
}