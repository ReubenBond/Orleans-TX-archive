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
    public class StockLevel : IComposedOperation<Tuple<bool, string>>
    {
        // get, for the latest 20 orders of a given district, 
        // the stock level of the items involved in those orders,
        // return a list of the items with stock level slower than Threshold.

        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public int Threshold { get; set; }

        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            List<Task<List<string>>> getItemIdTasks = new List<Task<List<string>>>();
            List<Task<int>> getStockTasks = new List<Task<int>>();
            int LowStockCount = 0;

            // get the latest 20 orders for the district
            string[] LatestOrdersId = await context.Perform(new DistrictOrderList.GetOrderList
            {
                DistrictOrderListId = Support.DistrictOrderList(DistrictId)
            });

            // for each of the latest 20 orders get the item Ids in them.
            foreach (string orderId in LatestOrdersId)
            {
                var getItemIdTask = context.Perform(new Order.GetItemIds()
                {
                    OrderId = orderId
                });
                getItemIdTasks.Add(getItemIdTask);

                // parallel is o.k. because we are running in causal mode
                //if (AvoidDeadlocks) // concurrent stock level transactions access orders in order.
                //    await getItemIdTask;
            }
            await Task.WhenAll(getItemIdTasks);

            List<string> ItemIdList = new List<string>();
     
            foreach (Task<List<string>> OrderStateTask in getItemIdTasks)
                ItemIdList.AddRange(OrderStateTask.Result);

            List<string> ItemIdListNoDuplicates = ItemIdList.Distinct().ToList();
            
            if (AvoidDeadlocks)//sort the list by itemId to access them in order.
                ItemIdListNoDuplicates.Sort((a, b) => a.CompareTo(b));

            // get, for each item id, the current stock.
            for (int i = 0; i< ItemIdListNoDuplicates.Count; i++)
            {
                var getStockTask = context.Perform(new Stock.GetItemStock()
                {
                    StockId = Support.createStockId(ItemIdListNoDuplicates[i], WarehouseId),
                });
                getStockTasks.Add(getStockTask);
                
                // parallel is o.k. because we are running in causal mode
                //if (AvoidDeadlocks)
                //    await getStockTask;
            }
            await Task.WhenAll(getStockTasks);
            // count how many of the items have a stock smaller than Threshold.
            foreach(Task<int> Task in getStockTasks)
                if (Task.Result < Threshold)
                    LowStockCount++;
            return new Tuple<bool, string>(true, $"StockLevel succesful: items with low stock: {LowStockCount}");
        }
    }
}