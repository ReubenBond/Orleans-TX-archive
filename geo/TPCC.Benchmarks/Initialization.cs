using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations;
using System.Diagnostics;
using TPCC.Operations;
using TPCC.Operations.StockBucket;
using TPCC.Operations.ItemBucket;

namespace TPCC.Benchmarks
{
    public static class Initialization
    {
        /// <summary>
        /// Create Warehouses following spec 4.3.3.1
        /// </summary>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <param name="myIndex">the partition to initialize</param>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> CreateWarehouses(IRobotContext context, BaseParameters parameters)
        {
            int myIndex = context.RobotNumber;
            if (myIndex == 0)
            {
                Random rnd = new Random();
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                context.Trace($"Initialization.CreateWarehouses: Robot {myIndex} Creating W00, the only warehouse that will be involved in this experiment...");
                var WarehouseCreationOp = new Operations.Warehouse.CreateWarehouse
                {
                    WarehouseId = "W00",
                    Name = "Christopher Warehouse",
                    Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), '0'),
                    Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), '0'),
                    City = "Sammamish City 0000",
                    State = "WA",
                    Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                    Tax = 0.11,
                    Balance = 300000.00
                };
                if (await operationsContext.Perform(WarehouseCreationOp))
                {
                    context.Trace($"Initialization.CreateWarehouses: Done with Warehouse creation task succesfully.");
                    return true;
                }
                else
                {
                    context.Trace("Initialization.CreateWarehouses: Warehouse creation task FAILED.");
                    return false;
                }
            }
            else
            {
                context.Trace($"I'm worker {myIndex}, not suppossed to create warehouses.");
                return true;
            }
        }

        /// <summary>
        /// Create Districts following spec 4.3.3.1
        /// </summary>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <param name="myIndex">the partition to initialize</param>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> CreateDistricts(IRobotContext context, BaseParameters parameters)
        {
            int myIndex = context.RobotNumber;
            if (myIndex == 0)
            {
                Random rnd = new Random();
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                context.Trace($"Robot {myIndex} Creating Districts in W00...");
                List<Task<bool>> DistrictCreationTasks = new List<Task<bool>>();
                for (int i=0; i < (parameters.NumberOfDistricts); i++)
                {
                    var DistrictCreationOp = new Operations.District.CreateDistrict
                    {
                        DistrictId = "W00-D" + i.ToString(),
                        Name = "District0" + (i).ToString(),
                        Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        City = "Sammamish City 000" + (i).ToString(),
                        State = "WA",
                        Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                        Tax = (double)rnd.Next(0, 2000) / 10000,
                        Balance = 30000.00,
                        NextOrderId = 1
                    };
                    DistrictCreationTasks.Add(operationsContext.Perform(DistrictCreationOp));
                }
                await Task.WhenAll(DistrictCreationTasks);
                foreach (Task<bool> Task in DistrictCreationTasks)
                {
                    if (!Task.Result)
                    {
                        return false;
                    }
                }
                context.Trace($"Done with District creation.");
                return true;
            }
            else
            {
                context.Trace($"I'm worker {myIndex}, not suppossed to create districts.");
                return true;
            }
        }


        ///// <summary>
        ///// Create Items following spec 4.3.3.1
        ///// </summary>
        ///// <param name="numPartitions">the total number of partitions</param>
        ///// <param name="myIndex">the partition to initialize</param>
        ///// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        ///// <returns></returns>
        //public static async Task<bool> PopulateItems(IRobotContext context, BaseParameters parameters, int maxConcurrency)
        //{
        //    int numPartitions = parameters.Robots;
        //    int myIndex = context.RobotNumber;

        //    context.Trace($"Robot {myIndex} Creating Items...");
        //    var operationsContext = OperationsClient.GetContext(parameters.Implementation);

        //    var itemCreationTasks = new ThrottledTaskList<Task>(maxConcurrency);

        //    int initialized = 0;

        //    var stopwatch = new Stopwatch();

        //    Random rnd = new Random();
        //    string Data;


        //    for (int i = myIndex; i < parameters.NumberOfItems; i += numPartitions)
        //    {
        //        if (rnd.Next(1, 100) <= 10)
        //        { // the item is "original" 10% of the times
        //            Data = "this is an original item " + i.ToString().PadLeft(5,'0') + " that can solve all pr";
        //        }
        //        else
        //        { // the item is not original
        //            Data = "this is an interesting item " + i.ToString().PadLeft(5, '0') + " that can solve all";
        //        }
        //        var ItemCreationOp = new Operations.Item.CreateItem
        //        {
        //            ItemId = "W00-I" + i.ToString().PadLeft(5, '0'),
        //            ImageId = rnd.Next(1, 10000).ToString(),
        //            Name = "Item" + i.ToString().PadLeft(5, '0') + "fill toreach 24",
        //            Price = i + 1,
        //            Data = Data,
        //        };    
        //        await itemCreationTasks.AddAsync(operationsContext.Perform(ItemCreationOp));
        //        initialized++;
        //    }

        //    await Task.WhenAll(itemCreationTasks);
        //    foreach (Task<bool> Task in itemCreationTasks)
        //    {
        //        if (!Task.Result)
        //        {
        //            return false;
        //        }
        //    }
        //    TimeSpan time = stopwatch.Elapsed;
        //    stopwatch.Stop();
        //    context.Trace($"Finished initializing items; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");
        //    return true;
        //}

        /// <summary>
        /// Create Stock following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> PopulateItemsAndStock(IRobotContext context, BaseParameters parameters, int maxConcurrency)
        {
            int numPartitions = parameters.Robots;
            int myIndex = context.RobotNumber;

            context.Trace($"Robot {myIndex} Populating Stock...");

            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            var CreationTasks = new ThrottledTaskList<Task>(maxConcurrency);

            int initialized = 0;

            var stopwatch = new Stopwatch();

            Random rnd = new Random();
            string Data;
            string[] StockDistrictInfo = new string[10];
            for (int i = 0; i < 10; i++)
            {
                StockDistrictInfo[i] = i.ToString().PadLeft(24, '0');
            }
            int ItemsPerBucket = parameters.NumberOfItems / parameters.ItemGrainBuckets;

            for (int bucketNumber = myIndex; bucketNumber < (parameters.ItemGrainBuckets); bucketNumber += numPartitions)
            {
                var StockBucketId = "W00-SB" + bucketNumber.ToString().PadLeft(Support.itemBucketIdStringSize, '0');
                SortedDictionary<string, StockLine> StockBucket = new SortedDictionary<string, StockLine>();

                var ItemBucketId = "W00-IB" + bucketNumber.ToString().PadLeft(Support.itemBucketIdStringSize, '0');
                SortedDictionary<string, ItemLine> ItemBucket = new SortedDictionary<string, ItemLine>();

                for (int itemInBucketNumber=0; itemInBucketNumber < ItemsPerBucket; itemInBucketNumber++)
                {
                    var itemNumber = bucketNumber * ItemsPerBucket + itemInBucketNumber;
                    var itemId = Support.createItemIdFromNumber(itemNumber, "W00");


                    // CREATE STOCK LINE
                    if (rnd.Next(1, 100) <= 10)
                    {
                        // the Stock is "original" 10% of the times
                        // meaning that it contains the "original" substring in its desctription.
                        Data = "this is an original Stock " + itemNumber.ToString().PadLeft(5, '0');
                    }
                    else
                    { // the Stock is not original
                        Data = "this is an interesting Stock " + itemNumber.ToString().PadLeft(5, '0');
                    }

                    var StockLine = new StockLine
                    {
                        Quantity = rnd.Next(10, 100),
                        StockInfoPerDistrict = StockDistrictInfo.ToList<string>(),
                        YTD = 0,
                        OrderCount = 0,
                        RemoteCount = 0,
                        StockData = Data,
                    };

                    StockBucket.Add(itemId, StockLine);


                    // CREATE ITEM LINE
                    if (rnd.Next(1, 100) <= 10)
                    { // the item is "original" 10% of the times
                        Data = "this is an original item " + itemNumber.ToString().PadLeft(5, '0') + " that can solve all pr";
                    }
                    else
                    { // the item is not original
                        Data = "this is an interesting item " + itemNumber.ToString().PadLeft(5, '0') + " that can solve all";
                    }
                    var ItemLine = new ItemLine
                    {
                        ImageId = rnd.Next(1, 10000).ToString(),
                        ItemName = itemId + "fill toreach 24",
                        ItemPrice = (double)rnd.Next(1, 100),
                        ItemData = Data,
                    };
                    ItemBucket.Add(itemId, ItemLine);
                }

                var StockBucketCreationOp = new Operations.StockBucket.CreateStockBucket
                {
                    StockBucketId = StockBucketId,
                    ItemStockDict = StockBucket
                };
                await CreationTasks.AddAsync(operationsContext.Perform(StockBucketCreationOp));

                context.Trace($"Created Stock bucket {StockBucketId}, containing:");
                foreach (KeyValuePair<string, StockLine> kvp in StockBucket)
                {
                    //textBox3.Text += ("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
                    context.Trace($"Key = {kvp.ToString()}, " +
                        $"OrderCount = {kvp.Value.OrderCount}, " +
                        $"Quantity = {kvp.Value.Quantity}, " +
                        $"RemoteCount = {kvp.Value.RemoteCount}, " +
                        $"StockData = {kvp.Value.StockData}, " +
                        $"StockInfoPerDistrict = {kvp.Value.StockInfoPerDistrict.ToString()}" +
                        $"");
                }

                var ItemBucketCreationOp = new Operations.ItemBucket.CreateItemBucket
                {
                    ItemBucketId = ItemBucketId,
                    ItemDict = ItemBucket
                };
                await CreationTasks.AddAsync(operationsContext.Perform(ItemBucketCreationOp));

                context.Trace($"Created Item bucket {ItemBucketId}, containing:");
                foreach (KeyValuePair<string, ItemLine> kvp in ItemBucket)
                {
                    //textBox3.Text += ("Key = {0}, Value = {1}", kvp.Key, kvp.Value);
                    context.Trace($"Key = {kvp.ToString()}, " +
                        $"ImageId = {kvp.Value.ImageId}, " +
                        $"ItemData = {kvp.Value.ItemData}, " +
                        $"ItemName = {kvp.Value.ItemName}, " +
                        $"ItemPrice = {kvp.Value.ItemPrice.ToString()}" +
                        $"");
                }

                initialized++;
            }

            await Task.WhenAll(CreationTasks);
            foreach (Task<bool> Task in CreationTasks)
            {
                if (!Task.Result)
                {
                    return false;
                }
            }
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            context.Trace($"Finished initializing items and stock; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");
            return true;
        }
        
        /// <summary>
        /// Create Customers following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> PopulateCustomers(IRobotContext context, BaseParameters parameters, int maxConcurrency)
        {
            int numPartitions = parameters.Robots;
            int myIndex = context.RobotNumber;

            context.Trace($"Robot {myIndex} populating Customers...");
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            var customerCreationTasks = new ThrottledTaskList<Task>(maxConcurrency);

            int initialized = 0;

            var stopwatch = new Stopwatch();

            string CreditLimitProbability;

            Random rnd = new Random();

            // TODO: Generate LastNames according to spec clause: 4.3.2.3 
            //string[] names = new string[10] { "BAR", "OUGHT", "ABLE", "PRI", "PRES", "ESE", "ANTI", "CALLY", "ATION", "EING" };
            string LastName;
            string LastNameCode;

            for (int districtNumber = 0; districtNumber< parameters.NumberOfDistricts -1; districtNumber++) {
                for (int customerNumber = myIndex; customerNumber < parameters.CustomersPerDistrict; customerNumber += numPartitions)
                {

                    if ((customerNumber + 1) <= (parameters.CustomersPerDistrict / 3))
                    {
                        LastNameCode = customerNumber.ToString().PadLeft(3, '0');
                    }
                    else
                    {
                        var RandomNumber = Support.NURand(1, 255, 0, 999);
                        LastNameCode = RandomNumber.ToString().PadLeft(3, '0');
                    }
                    LastName = LastNameCode;
                    //names[Convert.ToInt16(LastNameCode.ElementAt(0))] +
                    //        names[Convert.ToInt16(LastNameCode.ElementAt(1))] +
                    //        names[Convert.ToInt16(LastNameCode.ElementAt(2))];

                    if (rnd.Next(1, 100) <= 10)
                    {
                        CreditLimitProbability = "GC";
                    }
                    else
                    {
                        CreditLimitProbability = "BC";
                    }

                    var CustomerCreationOp = new Operations.Customer.CreateCustomer
                    {
                        CustomerId = "W00-D" + districtNumber.ToString() + "-C" + customerNumber.ToString().PadLeft(4, '0'),
                        Last = LastName,
                        Middle = "OE",
                        First = customerNumber.ToString().PadLeft(rnd.Next(8, 16), 'F'),
                        Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                        Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                        City = 3.ToString().PadLeft(rnd.Next(10, 20), 'C'),
                        Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                        Phone = customerNumber.ToString().PadLeft(16, 'P'),
                        Since = DateTime.Now,
                        Credit = CreditLimitProbability,
                        CreditLimit = 50000.00,
                        Discount = rnd.Next(0, 5) / 10.00,
                        Balance = -10,
                        YTD = 10.00,
                        paymentCount = 1,
                        deliveryCount = 0,
                        data = customerNumber.ToString().PadLeft(rnd.Next(300, 500), 'D')
                    };
                    await customerCreationTasks.AddAsync(operationsContext.Perform(CustomerCreationOp));
                    initialized++;
                }
            }

            await Task.WhenAll(customerCreationTasks);
            foreach (Task<bool> Task in customerCreationTasks)
            {
                if (!Task.Result)
                {
                    return false;
                }
            }
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            context.Trace($"Finished initializing Customers; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");
            return true;
        }
    }
    }

