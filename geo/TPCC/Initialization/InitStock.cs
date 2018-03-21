using GeoBenchmarks.Common;
using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Order;
using TPCC.Operations.Stock;

namespace TPCC.Operations
{
    [Serializable, Immutable]

    /// <summary>
    /// Create Stock following spec 4.3.3.1
    /// </summary>
    public class InitStock : IComposedOperation<int>
    {
        public string WarehouseId { get; set; }
        public int SegmentNumber { get; set; }

        public int Parallelism { get; set; }


        public Parameters Parameters { get; set; }


        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<int> Execute(IContext context)
        {
            var CreationTasks = new ThrottledTaskList<Task>(Parallelism);
            string Data;
            char brandGeneric;

            string[] StockDistrictInfo = new string[Parameters.NumberOfDistricts];
            for (int i = 0; i < Parameters.NumberOfDistricts; i++)
            {
                StockDistrictInfo[i] = i.ToString().PadLeft(24, WarehouseId[WarehouseId.Length - 1]);
            }

            Random localrandom = new Random(Parameters.RandomSeed ^ SegmentNumber ^ WarehouseId.GetHashCode());

            for (int itemNumber = SegmentNumber; itemNumber < Parameters.NumberOfItems; itemNumber += Parameters.Segments)
            {
                var itemId = Support.createItemIdFromNumber((int)itemNumber);
                var stockId = Support.createStockId(itemId, WarehouseId);

                var itemInfo = await context.Perform(new Item.GetItemInfo()
                {
                    ItemId = itemId
                });

                // CREATE STOCK LINE
                if (localrandom.Next(1, 100) <= 10)
                {
                    // the Stock is "original" 10% of the times
                    // meaning that it contains the "original" substring in its desctription.
                    Data = "this is an original Stock " + itemNumber.ToString().PadLeft(5, '0');
                    brandGeneric = itemInfo.ItemData.Contains("original") ? 'B' : 'G';
                }
                else
                { // the Stock is not original
                    Data = "this is an interesting Stock " + itemNumber.ToString().PadLeft(5, '0');
                    brandGeneric = 'G';
                }

                var initialState = new StockState
                {
                    Quantity = localrandom.Next(10, 100),
                    StockInfoPerDistrict = StockDistrictInfo,
                    YTD = 0,
                    OrderCount = 0,
                    RemoteCount = 0,
                    StockData = Data,
                    ItemPrice = itemInfo.ItemPrice,
                    BrandGeneric = brandGeneric
                };

                // Create a task that will insert the stock data
                var StockBucketCreationOp = new Operations.Stock.Create
                {
                    StockId = stockId,
                    InitialState = initialState,
                };
                await CreationTasks.AddAsync(context.Perform(StockBucketCreationOp));

                //if (tracer != null)
                //{
                //    tracer.Trace($"Creating Stock {stockId}, containing " +
                //            $"Key = {stockId}, " +
                //            $"OrderCount = {initialState.OrderCount}, " +
                //            $"Quantity = {initialState.Quantity}, " +
                //            $"RemoteCount = {initialState.RemoteCount}, " +
                //            $"StockData = {initialState.StockData}, " +
                //            $"StockInfoPerDistrict = {initialState.StockInfoPerDistrict.ToString()}" +
                //            $"");
                //}
            }

            await Task.WhenAll(CreationTasks);

            return CreationTasks.Count();
        }
    }
}