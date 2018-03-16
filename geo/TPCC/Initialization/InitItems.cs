using GeoBenchmarks.Common;
using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations.Item;
using TPCC.Operations.Order;

namespace TPCC.Operations
{
    [Serializable, Immutable]

    /// <summary>
    /// Create Items following spec 4.3.3.1
    /// </summary>
    public class InitItems : IComposedOperation<int>
    {
        public int SegmentNumber { get; set; }

        public int Parallelism { get; set; }

        public Parameters Parameters { get; set; }


        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        public async Task<int> Execute(IContext context)
        {
            var CreationTasks = new ThrottledTaskList<Task>(Parallelism);
            string Data;

            Random localrandom = new Random(Parameters.RandomSeed ^ SegmentNumber);

            for (int itemNumber = SegmentNumber; itemNumber < Parameters.NumberOfItems; itemNumber += Parameters.Segments)
            {
                var itemId = Support.createItemIdFromNumber(itemNumber);

                // CREATE ITEM LINE
                if (localrandom.Next(1, 100) <= 10)
                { // the item is "original" 10% of the times
                    Data = "this is an original item " + itemNumber.ToString().PadLeft(5, '0') + " that can solve all pr";
                }
                else
                { // the item is not original
                    Data = "this is an interesting item " + itemNumber.ToString().PadLeft(5, '0') + " that can solve all";
                }
                var initialState = new ItemState
                {
                    ImageId = localrandom.Next(1, 10000).ToString(),
                    ItemName = itemId + "fill toreach 24",
                    ItemPrice = (double)localrandom.Next(1, 100),
                    ItemData = Data,
                };

                var ItemCreationOp = new Operations.Item.Create
                {
                    ItemId = itemId,
                    InitialState = initialState
                };

                await CreationTasks.AddAsync(context.Perform(ItemCreationOp));

                //tracer?.Trace($"Creating Item {itemId}" +
                //            $"ImageId = {initialState.ImageId}, " +
                //            $"ItemData = {initialState.ItemData}, " +
                //            $"ItemName = {initialState.ItemName}, " +
                //            $"ItemPrice = {initialState.ItemPrice.ToString()}" +
                //            $"");
            }

            // wait for all item creation tasks to finish.
            await Task.WhenAll(CreationTasks);

            return CreationTasks.Count;
        }
    }
}