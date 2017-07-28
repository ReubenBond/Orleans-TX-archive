using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable]
    public class NewOrder : IComposedOperation<bool>
    {
        /// <summary>
        /// Warehouse identifier; constant per client.
        /// </summary>
        public string WarehouseId;

        /// <summary>
        /// District identifier; uniformly at random from 1 - 10.
        /// </summary>
        public string DistrictId;

        /// <summary>
        /// Non-uniformly selected customer identifier.
        /// </summary>
        public string CustomerId;

        /// <summary>
        /// Order lines; uniformly random between 5 - 15.
        /// </summary>
        public List<OrderLine> OrderLines;

        /// <summary>
        /// Can all of the items be serviced by the local warehouse?
        /// </summary>
        public bool AllLocal;

        /// <summary>
        /// Specifies that we require this operation to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
            // i.Warehouse(W_ID).get_tax_value()
            Task<double> GetWarehouseTaxValue = context.Perform(new Warehouse.GetTaxValue()
            {
                WarehouseId = WarehouseId
            });
            // we defer getting the value from the tax to the end.
            // ii.District(D_ID).get_order_info()
            // TODO: the following function only returns the tax now.
            Tuple<double, int> DistrictTaxAndOrderId = await context.Perform(new District.GetOrderInfo()
            {
                DistrictId = DistrictId
            });

            // iii.Customer(C_ID).get_order_info()
            Tuple<double, String, double, string> CustomerOrderInfo = await context.Perform(new Customer.GetOrderInfo()
            {
                CustomerId = CustomerId
            });

            // CREATE THE NEW ORDER'S ID
            int CustomerNewOrderId = Convert.ToInt32(CustomerOrderInfo.Item4.Substring(11, 4)) + 1; //lastOrderId in client info +1
            string NewOrderId = CustomerId + "-" + CustomerNewOrderId.ToString();

            //vi.District(D_ID).add_new_order(O_ID)
            await context.Perform(new District.AddNewOrder()
            {
                DistrictId = DistrictId,
                OrderId = NewOrderId
            });

            //   viii.For each I_ID row in listOfItemGrainIds
            // request info to stock grains and update stock(each in parallel)
            List<Task<Tuple<string, string>>> GetStockInfoTasks = new List<Task<Tuple<string, string>>>();
            foreach (OrderLine OL in OrderLines)
            {
                //2) stockInfo = { S_DATA, D_INFO} = Stock(I_ID).update_stock(I_ID, D_ID, OL_QTTY)    
                GetStockInfoTasks.Add(context.Perform(new Stock.UpdateStock()
                {
                    StockId = OL.ItemId + "-S",
                    DistrictId = this.DistrictId,
                    Quantity = OL.Quantity
                }));
            }
            await Task.WhenAll(GetStockInfoTasks);

            // request info to item grain (each in parallel)
            List<Task<Tuple<float, string, string>>> GetItemInfoTasks = new List<Task<Tuple<float, string, string>>>();
            int i = 0;
            //List<string> ItemsInfo = new List<string>();
            foreach (OrderLine OrderLine in OrderLines)
            {
                //1) itemInfo { itemName, itemData, stockData, itemPrice, districtInfo} = Item(I_ID).get_info(I_ID)
                // the following happens witin the call to getItemInfo, by passing it the Stock data got before.
                //4) If I_DATA and S_DATA contain "Original"
                //      a) Item.updateBrandInfo(true)
                //   Else
                //       a) Item.updateBrandInfo(false)
                GetItemInfoTasks.Add(context.Perform(new Item.GetItemInfo()
                {
                    StockData = GetStockInfoTasks[i].Result.Item1,
                    ItemId = OrderLine.ItemId
                }));
                i++;
            }
            await Task.WhenAll(GetItemInfoTasks);

            double TotalOrderAmount = 0;
            for (i = 0; i < OrderLines.Count; i++)
            {
                // 3) Amount = itemPrice * OL_QTTY
                OrderLines[i].Ammount = GetItemInfoTasks[i].Result.Item1;
                // 5) Order.addline(OL_ID, itemInfo + stockInfo) // check spec when implementing on how to update the various fields of the order line.
                OrderLines[i].DistrictInfo = GetStockInfoTasks[i].Result.Item2;
                // 6) TotalAmount += Amount
                TotalOrderAmount += GetItemInfoTasks[i].Result.Item1;
            }

            //   ix.totalAmount = TotalAmount * (1-C_DISCOUNT) * (1 + W_TAX + D_TAX)
            double WarehouseTax = await GetWarehouseTaxValue;
            TotalOrderAmount = TotalOrderAmount * (1-CustomerOrderInfo.Item1) * (1 +WarehouseTax + DistrictTaxAndOrderId.Item1);
            //   x.Store order.

            // v.O_ID = Order.new(D_ID, C_ID_ O_ALL_LOCAL, ol_cnt).
            // moved the creation and insertion of the order to the end, as only now we have the total amount.
            string OrderId = await context.Perform(new Order.Create()
            {
                OrderId = NewOrderId,
                CustomerId = CustomerId,
                AllLocal = AllLocal,
                OrderLines = OrderLines,
                TotalAmount = TotalOrderAmount
            });

            return true;
        }
    }
}