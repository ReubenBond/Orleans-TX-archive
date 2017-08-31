using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using GeoBenchmarks.Operations;
using System.Diagnostics;
using TPCC.Operations;
using TPCC.Operations.StockBucket;
using TPCC.Operations.ItemBucket;
using TPCC.Operations.Order;
using TPCC.Operations.District;
using TPCC.Operations.Customer;

namespace TPCC.Benchmarks
{
    public static class Initialization
    {
        // Calls the individual init function of each TPCC entity. E.g., customers, districts, etc.
        public static async Task InitTPCC(ITracingRobotContext context, BaseParameters parameters, int NumRobots)
        {
            if (parameters.InitializeDB)
            {

                context.Trace($"InitializeRobot :{context.RobotNumber};" +
                    $"Warehouses: {parameters.NumberOfWarehouses};" +
                    $"Districts: {parameters.NumberOfDistricts};" +
                    $"CustomersPerDistrict: {parameters.CustomersPerDistrict};" +
                    $"Items: {parameters.NumberOfItems};" +
                    $"Debug mode: {parameters.IsDebugTest};" +
                    $"Debug mode: {parameters.commentsOn};" +
                    $"");

                int maxConcurrency = 100;

                context.Trace("InitializeRobot: create warehouses");
                if (!await Initialization.CreateWarehouses(context, parameters))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed creating warehouses!");
                }
                context.Trace("InitializeRobot: create districts");
                if (!await Initialization.CreateDistricts(context, parameters, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Districts!");
                }
                context.Trace("InitializeRobot: create customers");
                if (!await Initialization.PopulateCustomersAndHistory(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Customers!");
                }

                context.Trace("InitializeRobot: create items...");
                if (!await Initialization.PopulateItems(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Items!");
                }

                context.Trace("InitializeRobot: create stock per district");
                if (!await Initialization.PopulateStock(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Stock!");
                }

                context.Trace("InitializeRobot: create orders");
                if (!await Initialization.PopulateOrders(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Orders!");
                }


                context.Trace("Done populating the database acording to TPCC spec.");
            }
            else
                context.Trace($"InitializeRobot :{context.RobotNumber}: Initialization is disabled. Nothing to do here.");
        }

        /// <summary>
        /// Create Warehouses following spec 4.3.3.1
        /// </summary>
        /// <returns></returns>
        public static async Task<bool> CreateWarehouses(ITracingRobotContext context, BaseParameters parameters)
        {
            int myIndex = context.RobotNumber;
            if (myIndex == 0)
            {
                Random rnd = new Random();
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                List<Task> warehouseCreationTasks = new List<Task>();
                for (int warehouseNumber = 0; warehouseNumber < parameters.NumberOfWarehouses; warehouseNumber++)
                {

                    context.Trace($"Initialization.CreateWarehouses: Robot {myIndex} Creating warehouse {warehouseNumber}...");
                    var WarehouseCreationOp = new Operations.Warehouse.CreateWarehouse
                    {
                        WarehouseId = Support.createWarehouseId(warehouseNumber),
                        Name = "Christopher Warehouse " + warehouseNumber.ToString(),
                        Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        City = "Sammamish City " + warehouseNumber.ToString().PadLeft(4, '0'),
                        State = "WA",
                        Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                        Tax = 0.11,
                        Balance = 300000.00
                    };
                    warehouseCreationTasks.Add(operationsContext.Perform(WarehouseCreationOp));
                }
                await Task.WhenAll(warehouseCreationTasks);
                context.Trace("done creating warehouses.");
                return true;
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
        public static async Task<bool> CreateDistricts(ITracingRobotContext context, BaseParameters parameters, int numRobots)
        {
            List<Task> DistrictCreationTasks = new List<Task>();
            for (int warehouseNumber = 0; warehouseNumber < parameters.NumberOfWarehouses; warehouseNumber++)
            {
                string warehouseId = Support.createWarehouseId(warehouseNumber);
                Random rnd = new Random();
                var operationsContext = OperationsClient.GetContext(parameters.Implementation);
                context.Trace($"Robot {context.RobotNumber} Creating Districts in " + warehouseId + "...");

                for (int districtNumber = context.RobotNumber; districtNumber < (parameters.NumberOfDistricts); districtNumber += numRobots)
                {
                    // create new order list including the last 30% of the new orders created by the new order population.
                    List<string> NewOrdersPerDistrictList = new List<string>();
                    for (int orderNumber = parameters.CustomersPerDistrict * 7 / 10; orderNumber < parameters.CustomersPerDistrict; orderNumber++)
                    {
                        NewOrdersPerDistrictList.Add(Support.createOrderId(Support.createDistrictId(districtNumber, warehouseId), orderNumber));
                    }
                    var districtId = Support.createDistrictId(districtNumber, warehouseId);
                    var DistrictCreationOp = new Operations.District.CreateDistrict
                    {
                        DistrictId = warehouseId + "-D" + districtNumber.ToString(),
                        Name = "District0" + (districtNumber).ToString(),
                        Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), '0'),
                        City = "Sammamish City 000" + (districtNumber).ToString(),
                        State = "WA",
                        Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                        Tax = (double)rnd.Next(0, 2000) / 10000,
                        Balance = 30000.00,
                        NextOrderId = parameters.CustomersPerDistrict,
                    };
                    DistrictCreationTasks.Add(operationsContext.Perform(DistrictCreationOp));

                    var DistrictOrderQueueCreationTask = new Operations.DistrictNewOrderQueue.Create
                    {
                        NewDistrictOrderQueueId = Support.DistrictQueue(districtId),
                        NewOrderQueue = new Queue<string>(NewOrdersPerDistrictList),
                    };
                    DistrictCreationTasks.Add(operationsContext.Perform(DistrictOrderQueueCreationTask));

                    var DistrictOrderListCreationTask = new Operations.DistrictOrderList.Create
                    {
                        DistrictOrderListId = Support.DistrictOrderList(districtId),
                        OrderIdList = NewOrdersPerDistrictList
                    };
                    DistrictCreationTasks.Add(operationsContext.Perform(DistrictOrderListCreationTask));

                }
            }
            await Task.WhenAll(DistrictCreationTasks);
            context.Trace($"Done with District creation.");
            return true;
        }

        /// <summary>
        /// Create Items following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> PopulateItems(ITracingRobotContext context, BaseParameters parameters, int maxConcurrency, int numRobots)
        {
            int ItemsPerBucket = parameters.NumberOfItems / parameters.ItemGrainBuckets;
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);
            var CreationTasks = new ThrottledTaskList<Task>(maxConcurrency);
            int initialized = 0;
            var stopwatch = new Stopwatch();
            Random rnd = new Random();
            string Data;
            string[] StockDistrictInfo = new string[10];

            //Populate items.
            context.Trace($"Robot {context.RobotNumber} Populating Items...");
            // PARALALLELIZE BUCKET CREATION PER ROBOT
            for (int bucketNumber = context.RobotNumber; bucketNumber < (parameters.ItemGrainBuckets); bucketNumber += numRobots)
            {
                var ItemBucketId = Support.createItemBucketIdFromNumber(bucketNumber);
                var ItemBucket = new SortedDictionary<string, ItemLine>();

                for (int itemInBucketNumber = 0; itemInBucketNumber < ItemsPerBucket; itemInBucketNumber++)
                {
                    var itemNumber = bucketNumber * ItemsPerBucket + itemInBucketNumber;
                    var itemId = Support.createItemIdFromNumber(itemNumber);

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
                var ItemBucketCreationOp = new Operations.ItemBucket.CreateItemBucket
                {
                    ItemBucketId = ItemBucketId,
                    ItemDict = ItemBucket
                };
                await CreationTasks.AddAsync(operationsContext.Perform(ItemBucketCreationOp));
                initialized++;

                if (parameters.commentsOn)
                {
                    context.Trace($"Creating Item bucket {ItemBucketId}, containing:");
                    foreach (KeyValuePair<string, ItemLine> kvp in ItemBucket)
                    {
                        context.Trace($"Key = {kvp.ToString()}, " +
                            $"ImageId = {kvp.Value.ImageId}, " +
                            $"ItemData = {kvp.Value.ItemData}, " +
                            $"ItemName = {kvp.Value.ItemName}, " +
                            $"ItemPrice = {kvp.Value.ItemPrice.ToString()}" +
                            $"");
                    }
                }
            }

            // wait for all item creation tasks to finish.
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
            context.Trace($"Finished initializing items; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");
            return true;
        }


            /// <summary>
            /// Create Stock following spec 4.3.3.1
            /// </summary>
            /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
            /// <returns></returns>
            public static async Task<bool> PopulateStock(ITracingRobotContext context, BaseParameters parameters, int maxConcurrency, int numRobots)
        {
            int ItemsPerBucket = parameters.NumberOfItems / parameters.ItemGrainBuckets;
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);
            var CreationTasks = new ThrottledTaskList<Task>(maxConcurrency);
            int initialized = 0;
            var stopwatch = new Stopwatch();
            Random rnd = new Random();
            string Data;
            string[] StockDistrictInfo = new string[10];

            // create stock buckets per warehouse.
            for (int warehouseNumber = 0; warehouseNumber < parameters.NumberOfWarehouses; warehouseNumber++)
            {
                var warehouseId = Support.createWarehouseId(warehouseNumber);
                context.Trace($"Robot {context.RobotNumber} Populating Stock for warehouse " + warehouseId + "...");
                for (int i = 0; i < parameters.NumberOfDistricts; i++)
                {
                    StockDistrictInfo[i] = i.ToString().PadLeft(24, warehouseId[warehouseId.Length - 1]);
                }
                // PARALALLELIZE BUCKET CREATION PER ROBOT
                for (int bucketNumber = context.RobotNumber; bucketNumber < (parameters.ItemGrainBuckets); bucketNumber += numRobots)
                {
                    var StockBucketId = Support.createStockBucketIdFromNumber(bucketNumber, warehouseId);
                    Dictionary<string, StockLine> StockBucket = new Dictionary<string, StockLine>();

                    for (int itemInBucketNumber = 0; itemInBucketNumber < ItemsPerBucket; itemInBucketNumber++)
                    {
                        var itemNumber = bucketNumber * ItemsPerBucket + itemInBucketNumber;
                        var itemId = Support.createItemIdFromNumber(itemNumber);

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
                    }

                    // Create a task that will insert the created bucket in the database.
                    var StockBucketCreationOp = new Operations.StockBucket.CreateStockBucket
                    {
                        StockBucketId = StockBucketId,
                        ItemStockDict = StockBucket
                    };
                    await CreationTasks.AddAsync(operationsContext.Perform(StockBucketCreationOp));

                    if (parameters.commentsOn)
                    {
                        context.Trace($"Creating Stock bucket {StockBucketId}, containing:");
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
                    }
                    initialized++;
                }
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
        /// Create Lists of Customers to be retrieved by last name.
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> PopulateCustomersAndHistory(ITracingRobotContext context, BaseParameters parameters, int maxConcurrency, int numRobots)
        {
            int numPartitions = numRobots;
            int myIndex = context.RobotNumber;

            context.Trace($"Robot {myIndex} populating Customers...");
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);

            var customerAndHistoryCreationTasks = new ThrottledTaskList<Task>(maxConcurrency);

            var CustomerListCreationTasks = new ThrottledTaskList<Task>();


            int initialized = 0;

            var stopwatch = new Stopwatch();

            string CreditLimitProbability;

            Random rnd = new Random();

            // Generate String LastNames according to spec clause: 4.3.2.3 
            CustomerList[] DistrictOrderedLists = new CustomerList[10];
            string LastName;
            string LastNameCode;
            int LastNameNumber;

            for (int warehouseNumber = 0; warehouseNumber < parameters.NumberOfWarehouses; warehouseNumber++)
            {
                var warehouseId = Support.createWarehouseId(warehouseNumber);
                // Each worker creates ALL the customers in a district. Needed for concurrency control.
                // Otherwise, creating and populating the index lists is cumbersome.
                for (int districtNumber = context.RobotNumber; districtNumber < parameters.NumberOfDistricts; districtNumber += numPartitions)
                {
                    // create 10 customer lists per district
                    for (int i = 0; i < 10; i++)
                    {
                        DistrictOrderedLists[i] = new CustomerList();
                    }
                    var DistrictId = Support.createDistrictId(districtNumber, warehouseId);
                    for (int customerNumberInDistrict = myIndex; customerNumberInDistrict < parameters.CustomersPerDistrict; customerNumberInDistrict++)
                    {

                        // create the customer's last name.
                        if ((customerNumberInDistrict + 1) <= (parameters.CustomersPerDistrict / 3))
                            LastNameNumber = customerNumberInDistrict;
                        else
                            LastNameNumber = Support.NURand(rnd, parameters.Constant, 255, 0, 999);

                        LastName = Support.createCustomerLastName(LastNameNumber);
                        var FirstName = customerNumberInDistrict.ToString().PadLeft(rnd.Next(8, 16), 'F');
                        var CustomerId = Support.createCustomerId(customerNumberInDistrict, DistrictId);


                        // define the credit limit probability
                        if (rnd.Next(1, 100) <= 10)
                        {
                            CreditLimitProbability = "GC";
                        }
                        else
                        {
                            CreditLimitProbability = "BC";
                        }

                        // Create the customer Info to be created.
                        var CustomerInfo = new Operations.Customer.CustomerInfo
                        {
                            LastName = LastName,
                            MiddleName = "OE",
                            FirstName = FirstName,
                            Street1 = 1.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                            Street2 = 2.ToString().PadLeft(rnd.Next(10, 20), 'S'),
                            City = 3.ToString().PadLeft(rnd.Next(10, 20), 'C'),
                            Zip = rnd.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                            Phone = customerNumberInDistrict.ToString().PadLeft(16, 'P'),
                            Since = DateTime.Now,
                            Credit = CreditLimitProbability,
                            CreditLimit = 50000.00,
                            Discount = rnd.Next(0, 5) / 10.00,
                            Balance = -10.00,
                            State = "WA"
                        };

                        // add the customer to the list per lastname:
                        var ListForThisCustomer = LastNameNumber / 100;
                        // check if there are customers with this last name in the list, otherwise create a new 
                        // ordereddict for customers with that last name.
                        if (!DistrictOrderedLists[ListForThisCustomer].ContainsKey(LastName))
                            DistrictOrderedLists[ListForThisCustomer].Add(LastName, new SortedDictionary<string, string>());
                        DistrictOrderedLists[ListForThisCustomer][LastName].Add(FirstName, CustomerId);
                        


                        // create the transactional operation
                        var CustomerCreationOp = new Operations.Customer.CreateCustomer
                        {
                            CustomerId = CustomerId,
                            CustomerInfo = CustomerInfo,
                            YTD = 10.00,
                            paymentCount = 1,
                            deliveryCount = 0,
                            Data = customerNumberInDistrict.ToString().PadLeft(rnd.Next(300, 500), 'D'),
                        };
                        await customerAndHistoryCreationTasks.AddAsync(operationsContext.Perform(CustomerCreationOp));

                        // create the transactional operation for the history
                        var HistoryCreationOp = new Operations.History.CreateHistoryLine
                        {
                            HistoryId = warehouseId + "-D" + districtNumber.ToString() + "-H" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0'),
                            HistoryAmount = 10,
                            HistoryData = customerNumberInDistrict.ToString().PadLeft(rnd.Next(12, 24), 'H'),
                            isInit = true
                        };
                        await customerAndHistoryCreationTasks.AddAsync(operationsContext.Perform(HistoryCreationOp));

                        context.Trace($"Creating customer: {warehouseId + "-D" + districtNumber.ToString() + "-C" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0')}");
                        context.Trace($"Creating history: {warehouseId + "-D" + districtNumber.ToString() + "-H" + customerNumberInDistrict.ToString().PadLeft(Support.customerdStringSize, '0')}");
                        initialized++;

                    }

                    // create operations to create the customer's lists.
                    for (int i = 0; i < 10; i++)
                    {
                        var ListCreationOp = new Operations.Customer.CustomerListCreation
                        {
                            CustomerList = DistrictOrderedLists[i],
                            CustomerListId = Support.createCustomerListId(DistrictId, Support.LastNames[i])
                        };
                        await CustomerListCreationTasks.AddAsync(operationsContext.Perform(ListCreationOp));
                        context.Trace($"Creating CustomerList {i} with customerListID: {Support.createCustomerListId(DistrictId, Support.LastNames[i])} containing:");
                        if (DistrictOrderedLists[i].Count > 0)
                        {
                            foreach (KeyValuePair<string, SortedDictionary<string, string>> LastNames in DistrictOrderedLists[i])
                            {
                                context.Trace($"Lastname {LastNames.Key} contains names: ");
                                foreach (KeyValuePair<string, string> FirstNames in LastNames.Value)
                                {
                                    context.Trace($"FirstName: {FirstNames.Key}; CustomerId: {FirstNames.Value}");
                                }
                            }
                        }
                    }

                }
            }
            



            await Task.WhenAll(customerAndHistoryCreationTasks);
            await Task.WhenAll(CustomerListCreationTasks);
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            context.Trace($"Finished initializing Customers and History; {initialized} initialized in {time.TotalMilliseconds} milliseconds.");
            return true;
        }

     
        /// <summary>
        /// Create Orders following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public static async Task<bool> PopulateOrders(ITracingRobotContext context, BaseParameters parameters, int maxConcurrency, int numRobots)
        {
            int Initialized = 0;
            Stopwatch stopwatch = new Stopwatch();
            var operationsContext = OperationsClient.GetContext(parameters.Implementation);
            var OrderCreationTasks = new ThrottledTaskList<Task<Tuple<bool, string>>>(maxConcurrency);
            var CustomerUpdateLatestOrderIdTasks = new ThrottledTaskList<Task<Operations.Customer.SetLatestOrderIdAndGetInfo.Response>>(maxConcurrency);
            bool IsLocal = true; // all init orders are local according to spec.
            Random localrandom = new Random();
            for (int warehouseNumber = 0; warehouseNumber < parameters.NumberOfWarehouses; warehouseNumber++)
            {
                var WarehouseId = Support.createWarehouseId(warehouseNumber);
                for (int districtNumber = context.RobotNumber; districtNumber < parameters.NumberOfDistricts; districtNumber += numRobots)
                {
                    var DistrictId = WarehouseId + "-D" + districtNumber.ToString();
                    for (int orderNumber = 0; orderNumber < parameters.CustomersPerDistrict; orderNumber ++)
                    {
                        var CustomerId = Support.createCustomerId(parameters.CustomersPerDistrict - 1 - orderNumber, DistrictId);
                        var NewOrderId = Support.createOrderId(DistrictId, orderNumber);
                        DateTime NewOrderDateTime = DateTime.Now;
                        Tuple<List<OrderLine>, bool> OrderLines = OrderUtils.CreateOrderLines(context, orderNumber, localrandom, parameters.IsDebugTest, parameters.NumberOfItems, 1, WarehouseId, DistrictId, CustomerId, NewOrderDateTime, parameters.NumberOfWarehouses);
                        var TotalOrderAmount = 0.00;
                        foreach (OrderLine orderLine in OrderLines.Item1)
                            TotalOrderAmount += orderLine.Amount;

                        string CarrierId = null;
                        if (orderNumber >= parameters.CustomersPerDistrict * 7 / 10)
                            CarrierId = localrandom.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0');

                        if (parameters.commentsOn)
                        {
                            context.Trace($"Populating new order " +
                                $"with OrderId {NewOrderId}," +
                                $"DistrictId {DistrictId}," +
                                $"CarrierId {CarrierId}," +
                                $"CustomerId {CustomerId}," +
                                $"TotalAmount {TotalOrderAmount}," +
                                $".");
                            //foreach (OrderLine o in OrderLines)
                            //{
                            //    context.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, Amount {o.Amount} SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                            //}
                        }
                        await operationsContext.Perform(new Operations.Order.Create()
                        {
                            OrderId = NewOrderId,
                            DistrictId = DistrictId,
                            CustomerId = CustomerId,
                            AllLocal = IsLocal,
                            OrderLines = OrderLines.Item1,
                            TotalAmount = TotalOrderAmount,
                            CarrierId = CarrierId
                        });

                        // update the customer's latest order id, needed by the order-status transaction.
                        await CustomerUpdateLatestOrderIdTasks.AddAsync(operationsContext.Perform(new Operations.Customer.SetLatestOrderIdAndGetInfo()
                        {
                            NewOrderId = NewOrderId,
                            CustomerId = CustomerId
                        }));

                    }

                }
            }
            await Task.WhenAll(OrderCreationTasks);
            await Task.WhenAll(CustomerUpdateLatestOrderIdTasks);
            foreach (var Task in CustomerUpdateLatestOrderIdTasks)
            {
                if (Task.IsFaulted)
                {
                    context.Trace($"Error while adding orders to districts: {Task.Exception}");
                    return false;
                }
                else
                    context.Trace($"Updated Customer's new order status for customer:  {Task.Result.CustomerLastName}");

                Initialized++;
            }
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            context.Trace($"Robot {context.RobotNumber} Finished initializing Orders; {Initialized} initialized in {time.TotalMilliseconds} milliseconds.");
            return true;
        }
    }
}

