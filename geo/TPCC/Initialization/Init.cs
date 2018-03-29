using GeoBenchmarks.Common;
using Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TPCC.Operations
{ 
    /// <summary>
    /// Create TPCC database
    /// </summary>
    /// <returns>total number of storage operations issued</returns>
    [Serializable, Immutable]
    public class Init : IComposedOperation<int>
    {
        public Parameters Parameters { get; set; }

        public bool InitItems { get; set; }
        public int Offset { get; set; }
        public int Length { get; set; }

        public ExecutionMode RequiredMode => ExecutionMode.Causal;

        private Random random;

        private ITracer progress;

        public async Task<int> Execute(IContext context)
        {
            random = new Random(Parameters.RandomSeed);
            progress = context.Tracer;

            int volume = Length * Parameters.NumberOfDistricts * (Parameters.NumberOfItems + 5 * Parameters.CustomersPerDistrict);

            progress?.Trace($"InitializeRobot: " +
                $"InitItems={InitItems} Offset={Offset} Length={Length} " +
                $"Warehouses={Parameters.NumberOfWarehouses} " +
                $"Districts={Parameters.NumberOfDistricts} " +
                $"CustomersPerDistrict={Parameters.CustomersPerDistrict} " +
                $"Items={Parameters.NumberOfItems} " +
                $"Debug={Parameters.IsDebugTest} " +
                $"EstimatedVolume={volume} InitParallelism={Parameters.InitTaskParallelism}");

            var stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();

            int operations = 0;

            if (InitItems)
            {
                operations += await PopulateItems(context);
            }

            if (Length > 0)
            {
                operations += await CreateWarehouses(context);

                operations += await CreateDistricts(context);

                operations += await PopulateCustomersAndHistory(context);

                operations += await PopulateStock(context);

                operations += await PopulateOrders(context);
            }

            stopwatch.Stop();

            progress?.Trace($"InitializeRobot: Elapsed={stopwatch.ElapsedMilliseconds} Volume={operations} Speed={operations / stopwatch.Elapsed.TotalMilliseconds}kOps/sec");

            return operations;
        }

        /// <summary>
        /// Create Items following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public async Task<int> PopulateItems(IContext context)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var initialized = 0;

            var subParallelism = Math.Max(1, Parameters.InitTaskParallelism / (Parameters.Segments));
            var tasklist = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism / subParallelism);


            for (int segmentNumber = 0; segmentNumber < Parameters.Segments; segmentNumber++)
            {
                progress?.Trace($"InitializeRobot: populating items for segment {segmentNumber + 1}/{Parameters.Segments}");
                await tasklist.AddAsync(async () =>
                {
                    initialized += await context.Perform(new InitItems()
                    {
                        SegmentNumber = segmentNumber,
                        Parallelism = subParallelism,
                        Parameters = Parameters
                    });
                });
            }

            await Task.WhenAll(tasklist);
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            progress?.Trace($"Done with item initialization; {initialized} operations in {time.TotalMilliseconds} milliseconds.");
            return initialized;
        }



        /// <summary>
        /// Create Warehouses following spec 4.3.3.1
        /// </summary>
        /// <returns>total number of storage operations issued</returns>
        private async Task<int> CreateWarehouses(IContext context)
        {
            var warehouseCreationTasks = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism);

           progress?.Trace($"InitializeRobot: creating {Parameters.NumberOfWarehouses} warehouses...");
           for (int warehouseNumber = Offset; warehouseNumber < Offset + Length; warehouseNumber++)
            {
                await warehouseCreationTasks.AddAsync(context.Perform(new Operations.Warehouse.CreateWarehouse
                {
                    WarehouseId = Support.createWarehouseId(warehouseNumber),
                    Name = "Christopher Warehouse " + warehouseNumber.ToString(),
                    Street1 = 1.ToString().PadLeft(random.Next(10, 20), '0'),
                    Street2 = 2.ToString().PadLeft(random.Next(10, 20), '0'),
                    City = "Sammamish City " + warehouseNumber.ToString().PadLeft(4, '0'),
                    State = "WA",
                    Zip = random.Next(0, 9999).ToString().PadLeft(4, '0') + "11111",
                    Tax = 0.11,
                    Balance = 300000.00
                }));
            }

            await Task.WhenAll(warehouseCreationTasks);
            progress?.Trace("done with warehouse creation.");

            return warehouseCreationTasks.Count;
        }

        /// <summary>
        /// Create Districts following spec 4.3.3.1
        /// </summary>
        /// <param name="numPartitions">the total number of partitions</param>
        /// <returns>total number of storage operations issued</returns>
        public async Task<int> CreateDistricts(IContext context)
        {
            var DistrictCreationTasks = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism);

            for (int warehouseNumber = Offset; warehouseNumber < Offset + Length; warehouseNumber++)
            {
                string warehouseId = Support.createWarehouseId(warehouseNumber);
                Random rnd = new Random();

                progress?.Trace($"InitializeRobot: creating {Parameters.NumberOfDistricts} districts in warehouse {warehouseNumber + 1}/{Parameters.NumberOfWarehouses}");

                for (int districtNumber = 0; districtNumber < Parameters.NumberOfDistricts; districtNumber++)
                {
                    // create new order list including the last 30% of the new orders created by the new order population.
                    List<string> NewOrdersPerDistrictList = new List<string>();
                    for (int orderNumber = Parameters.CustomersPerDistrict * 7 / 10; orderNumber < Parameters.CustomersPerDistrict; orderNumber++)
                    {
                        NewOrdersPerDistrictList.Add(Support.createOrderId(Support.createDistrictId(districtNumber, warehouseId), orderNumber));
                    }
                    var districtId = Support.createDistrictId(districtNumber, warehouseId);
                   
                    await DistrictCreationTasks.AddAsync(context.Perform(new Operations.District.Create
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
                        NextOrderId = Parameters.CustomersPerDistrict,
                    }));

                    await DistrictCreationTasks.AddAsync(context.Perform(new Operations.DistrictNewOrderQueue.Create
                    {
                        NewDistrictOrderQueueId = Support.DistrictQueue(districtId),
                        InitialQueueContent = NewOrdersPerDistrictList.ToArray(),
                    }));

                    var latestOrders = NewOrdersPerDistrictList.Count > Support.numberOfOrdersForStockLevel ?
                        NewOrdersPerDistrictList.GetRange(NewOrdersPerDistrictList.Count - Support.numberOfOrdersForStockLevel, Support.numberOfOrdersForStockLevel)
                        : NewOrdersPerDistrictList;

                    await DistrictCreationTasks.AddAsync(context.Perform(new Operations.DistrictOrderList.Create
                    {
                        DistrictOrderListId = Support.DistrictOrderList(districtId),
                        InitialContents = latestOrders.ToArray(),
                    }));

                }
            }

            await Task.WhenAll(DistrictCreationTasks);
            progress?.Trace($"done with district creation.");

            return DistrictCreationTasks.Count;
        }

        /// <summary>
        /// Create Customers following spec 4.3.3.1
        /// Create Lists of Customers to be retrieved by last name.
        /// </summary>
        /// <param name="parallelism">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public async Task<int> PopulateCustomersAndHistory(IContext context)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var initialized = 0;

            var subParallelism = Math.Max(1, Parameters.InitTaskParallelism / (Length * Parameters.NumberOfDistricts));
            var tasklist = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism / subParallelism);

            for (int warehouseNumber = Offset; warehouseNumber < Offset + Length; warehouseNumber++)
            {
                var warehouseId = Support.createWarehouseId(warehouseNumber);
                // Each worker creates ALL the customers in a district. Needed for concurrency control.
                // Otherwise, creating and populating the index lists is cumbersome.
                for (int districtNumber = 0; districtNumber < Parameters.NumberOfDistricts; districtNumber++)
                {
                    progress?.Trace($"InitializeRobot: populating {Parameters.CustomersPerDistrict} customers for warehouse {warehouseNumber + 1}/{Parameters.NumberOfWarehouses} district {districtNumber}");
                    await tasklist.AddAsync(async () =>
                    {
                        initialized += await context.Perform(new InitCustomers()
                        {
                            WarehouseId = warehouseId,
                            DistrictNumber = districtNumber,
                            Parallelism = subParallelism,
                            Parameters = Parameters,
                        });
                    });
                }
            }

            await Task.WhenAll(tasklist);
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            progress?.Trace($"done with customer and history initialization; {initialized} operations in {time.TotalMilliseconds} milliseconds.");
            return initialized;
        }


        /// <summary>
        /// Create Stock following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public async Task<int> PopulateStock(IContext context)
        {
            var stopwatch = new Stopwatch();
            stopwatch.Start();

            var initialized = 0;

            var subParallelism = Math.Max(1, Parameters.InitTaskParallelism / (Length * Parameters.Segments));
            var tasklist = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism / subParallelism);

            for (int warehouseNumber = Offset; warehouseNumber < Offset + Length; warehouseNumber++)
            {
                var warehouseId = Support.createWarehouseId(warehouseNumber);
                for (int segmentNumber = 0; segmentNumber < Parameters.Segments; segmentNumber++)
                {
                    progress?.Trace($"InitializeRobot: populating stock for warehouse {warehouseNumber + 1}/{Parameters.NumberOfWarehouses} segment {segmentNumber + 1}/{Parameters.Segments}");
                    await tasklist.AddAsync(async () =>
                    {
                        initialized += await context.Perform(new InitStock()
                        {
                            WarehouseId = warehouseId,
                            SegmentNumber = segmentNumber,
                            Parallelism = subParallelism,
                            Parameters = Parameters
                        });
                    });
                }
            }

            await Task.WhenAll(tasklist);
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            progress?.Trace($"Done with item and stock initialization; {initialized} operations in {time.TotalMilliseconds} milliseconds.");
            return initialized;
        }

        /// <summary>
        /// Create Orders following spec 4.3.3.1
        /// </summary>
        /// <param name="maxConcurrency">the maximum concurrency for issuing requests</param>
        /// <returns></returns>
        public async Task<int> PopulateOrders(IContext context)
        {
            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();
            int initialized = 0;

            var subParallelism = Math.Max(1, Parameters.InitTaskParallelism / (Length * Parameters.NumberOfDistricts));
            var tasklist = new ThrottledTaskList<Task>(Parameters.InitTaskParallelism / subParallelism);

            for (int warehouseNumber = Offset; warehouseNumber < Offset + Length; warehouseNumber++)
            {
                var WarehouseId = Support.createWarehouseId(warehouseNumber);
                for (int districtNumber = 0; districtNumber < Parameters.NumberOfDistricts; districtNumber++)
                {
                    progress?.Trace($"InitializeRobot: populating orders for warehouse {warehouseNumber + 1}/{Parameters.NumberOfWarehouses} district {districtNumber}");

                    await tasklist.AddAsync(async () =>
                    {
                        initialized += await context.Perform(new InitOrders()
                        {
                            WarehouseId = WarehouseId,
                            DistrictNumber = districtNumber,
                            Parallelism = subParallelism,
                            Parameters = Parameters
                        });
                    });
                }
            }

            await Task.WhenAll(tasklist);
            TimeSpan time = stopwatch.Elapsed;
            stopwatch.Stop();
            progress?.Trace($"Finished initializing Orders; {initialized} operations in {time.TotalMilliseconds} milliseconds.");
            return initialized;
        }

    }
}