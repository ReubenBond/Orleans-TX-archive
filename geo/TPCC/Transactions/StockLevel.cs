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
    public class StockLevel : IComposedOperation<Tuple<bool, string>>
    {
        // get, for the latest 20 orders of a given district, 
        // the stock level of the items involved in those orders,
        // return a list of the items with stock level slower than Threshold.

        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public int Threshold { get; set; }


        public int NumSegments { get; set; }
        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {       
            var ItemIdListNoDuplicates = await context.Perform(new StockLevelPart1()
            {
                DistrictId = DistrictId,
                AvoidDeadlocks = AvoidDeadlocks
            });

            var tasks = new List<Task<int>>();
            foreach (var s in 
                ItemIdListNoDuplicates
                .GroupBy(i => Support.getItemNumber(i) / NumSegments))
            {
                tasks.Add(context.Perform(new StockLevelPart2()
                {
                    WarehouseId = WarehouseId,
                    Segment = s.Key,
                    Threshold = Threshold,
                    ItemIdListNoDuplicates = s.ToList(),
                    AvoidDeadlocks = AvoidDeadlocks
                }));
            }
            await Task.WhenAll(tasks);

            return new Tuple<bool, string>(true, $"StockLevel successful: items with low stock: {tasks.Sum(t => t.Result)}");

        }
    }

    [Serializable, Immutable]
    public class StockLevelPart1 : IComposedOperation<List<string>>
    {
        public string DistrictId { get; set; }

        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<List<string>> Execute(IContext context)
        {
            // get the latest 20 orders for the district
            string[] LatestOrdersId = await context.Perform(new DistrictOrderList.GetOrderList
            {
                DistrictOrderListId = Support.DistrictOrderList(DistrictId)
            });

            // for each of the latest 20 orders get the item Ids in them.
            // throttle concurrent transactions because
            // the Orleans grain scheduler may starve prepare messages
            var getItemIdTasks = new List<Task<List<string>>>(30);
            for (int i = 0; i < LatestOrdersId.Length; i++)
            {
                getItemIdTasks.Add(context.Perform(new Order.GetItemIds()
                {
                    OrderId = LatestOrdersId[i]
                }));

               // if (AvoidDeadlocks) // concurrent stock level transactions access orders in order.
                //    await getItemIdTasks[i];
            }
            await Task.WhenAll(getItemIdTasks);

            List<string> ItemIdList = new List<string>();

            foreach (Task<List<string>> OrderStateTask in getItemIdTasks)
                ItemIdList.AddRange(OrderStateTask.Result);

            List<string> ItemIdListNoDuplicates = ItemIdList.Distinct().ToList();

            if (AvoidDeadlocks)//sort the list by itemId to access them in order.
                ItemIdListNoDuplicates.Sort((a, b) => a.CompareTo(b));

            return ItemIdList;
        }
    }

    [Serializable, Immutable]
    public class StockLevelPart2 : IComposedOperation<int>
    {
        // get, for the latest 20 orders of a given district, 
        // the stock level of the items involved in those orders,
        // return a list of the items with stock level slower than Threshold.

        public string WarehouseId { get; set; }
        public int Segment { get; set; }
        public int Threshold { get; set; }
        public List<string> ItemIdListNoDuplicates { get; set; }

        public bool AvoidDeadlocks { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<int> Execute(IContext context)
        {
            // get, for each item id, the current stock.
            var getStockTasks = new List<Task<int>>();
            for (int i = 0; i < ItemIdListNoDuplicates.Count; i++)
            {
                getStockTasks.Add(context.Perform(new Stock.GetItemStock()
                {
                    StockId = Support.createStockId(ItemIdListNoDuplicates[i], WarehouseId),
                }));

               // if (AvoidDeadlocks)
                //   await getStockTasks[i];
            }
            await Task.WhenAll(getStockTasks);

            // count how many of the items have a stock smaller than Threshold.
            int LowStockCount = 0;
            foreach (Task<int> Task in getStockTasks)
                if (Task.Result < Threshold)
                    LowStockCount++;
            return LowStockCount;
        }
    }
}