using GeoBenchmarks.Operations;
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
        public string WarehouseId { get; set; }
        public string DistrictId { get; set; }
        public int Threshold { get; set; }

        public int ItemsPerBucket;

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, string>> Execute(IContext context)
        {
            List<Task<List<string>>> getItemIdTasks = new List<Task<List<string>>>();
            List<Task<int>> getStockTasks = new List<Task<int>>();
            int LowStockCount = 0;
            // get the next order id for the district
            Task<int> GetNextOrderIdTask = context.Perform(new District.GetNextOrderId()
            {
                DistrictId = DistrictId
            });
            int NextOrderId = await GetNextOrderIdTask;
            if (GetNextOrderIdTask.IsFaulted)
                throw GetNextOrderIdTask.Exception;

            // for each of the latest 20 orders get the item Ids in them.
            for (int orderNumber = NextOrderId - 20; orderNumber < NextOrderId; orderNumber++)
            {
                getItemIdTasks.Add(context.Perform(new Order.GetItemIds()
                {
                    OrderId = Support.createOrderId(DistrictId, orderNumber)
                }));
            }
            await Task.WhenAll(getItemIdTasks);

            List<string> ItemIdList = new List<string>();

            foreach (Task<List<string>> OrderStateTask in getItemIdTasks)
            {
                if (OrderStateTask.IsFaulted)
                    return new Tuple<bool, string>(false, OrderStateTask.Exception.ToString());
                if (OrderStateTask.Result == null)
                    return new Tuple<bool, string>(false, $"The order did not exist!");
                ItemIdList.Concat(OrderStateTask.Result);
            }
            List<string> ItemIdListNoDuplicates = ItemIdList.Distinct().ToList();

            // get, for each item id, the current stock.
            foreach (string itemId in ItemIdListNoDuplicates)
            {
                getStockTasks.Add(context.Perform(new StockBucket.GetItemStock()
                {
                    StockBucketId = Support.getBucketForItem(itemId, ItemsPerBucket, 'S'),
                    itemId = itemId
                }));
            }
            await Task.WhenAll(getStockTasks);

            // count how many of the items have a stock smaller than Threshold.
            foreach(Task<int> Task in getStockTasks)
            {
                if (Task.IsFaulted)
                    return new Tuple<bool, string>(false, $"Stock level transaction failed when trying to get stock information for items: {ItemIdListNoDuplicates}.");
                if (Task.Result < Threshold)
                    LowStockCount++;
            }
            return new Tuple<bool, string>(true, $"{LowStockCount}");
        }
    }
}