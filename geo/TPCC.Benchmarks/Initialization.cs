using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using Operations;
using System.Diagnostics;
using TPCC.Operations;
using TPCC.Operations.Stock;
using TPCC.Operations.Item;
using TPCC.Operations.Order;
using TPCC.Operations.District;
using TPCC.Operations.Customer;
using TPCC.Operations.CustomerList;

namespace TPCC.Benchmarks
{
    public static class Initialization
    {
        // Calls the individual init function of each TPCC entity. E.g., customers, districts, etc.
        public static async Task InitTPCC(ITracingRobotContext context, BaseParameters parameters, int NumRobots, TestConfiguration testConfig)
        {
            if (context.RobotNumber == 0)
            {
                if (parameters.InitializeDB)
                {
                    int volume = parameters.NumberOfWarehouses * parameters.NumberOfDistricts * (parameters.NumberOfItems + 5 * parameters.CustomersPerDistrict);
                    int maxconcurrency = parameters.InitTaskParallelism / NumRobots;
                    context.Trace($"InitializeRobot start: " +
                        $"Warehouses={parameters.NumberOfWarehouses} " +
                        $"Districts={parameters.NumberOfDistricts} " +
                        $"CustomersPerDistrict={parameters.CustomersPerDistrict} " +
                        $"Items={parameters.NumberOfItems} " +
                        $"Debug={parameters.IsDebugTest} " +
                        $"EstimatedVolume={volume} EstimatedSpan={volume / maxconcurrency}");

                    var stopwatch = new System.Diagnostics.Stopwatch();
                    stopwatch.Start();

                    int operations = 0;

                    operations += await InitItems(context, parameters);

                    var tasks = new List<Task<int>>();
                    for (int i = 0; i < parameters.InitWarehouseParallelism; i++)
                    {
                        tasks.Add(InitWarehouses(context, parameters, i));
                    }

                    await Task.WhenAll(tasks);

                    operations += tasks.Sum(t => t.Result);

                    stopwatch.Stop();
                    context.Trace($"InitializeRobot done: Elapsed={stopwatch.ElapsedMilliseconds} Volume={operations}");
                }

                else
                    context.Trace($"InitializeRobot :{context.RobotNumber}: Initialization is disabled. Nothing to do here.");
            }
        }

        

        public static async Task<int> InitItems(ITracingRobotContext context, BaseParameters parameters)
        {
            context.Trace($"InitializeRobot start items");

            var stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();

            var operationsContext = Dispatcher.GetOperationsContext(parameters);

            var ops = await operationsContext.Perform(new Init()
            {
                InitItems = true,
                Offset = 0,
                Length = 0,
                Parameters = new Parameters()
                {
                    NumberOfWarehouses = parameters.NumberOfWarehouses,
                    NumberOfDistricts = parameters.NumberOfDistricts,
                    CustomersPerDistrict = parameters.CustomersPerDistrict,
                    NumberOfItems = parameters.NumberOfItems,
                    AvoidDeadlocks = parameters.AvoidDeadlocks,
                    InitTaskParallelism = parameters.InitTaskParallelism,
                    IsDebugTest = parameters.IsDebugTest,
                    RandomSeed = parameters.RandomSeed,
                    Segments = parameters.Segments,
                    Partitioning = parameters.Partitioning,
                },
            });

            stopwatch.Stop();
            context.Trace($"InitializeRobot done items: Elapsed={stopwatch.ElapsedMilliseconds} Volume={ops}");
            return ops;
        }

        public static async Task<int> InitWarehouses(ITracingRobotContext context, BaseParameters parameters, int partition)
        {
            int operations = 0;
            for (int i = 0; i < parameters.NumberOfWarehouses; i++)
            {
                if (i % parameters.InitWarehouseParallelism == partition)
                {
                    operations += await InitWarehouse(context, parameters, i);
                }
            }
            return operations;
        }

        public static async Task<int> InitWarehouse(ITracingRobotContext context, BaseParameters parameters, int warehouse)
        {
            context.Trace($"InitializeRobot start warehouse {warehouse})");

            var stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();

            var operationsContext = Dispatcher.GetOperationsContext(parameters);

            var ops = await operationsContext.Perform(new Init()
            {
                InitItems = false,
                Offset = warehouse,
                Length = 1,
                Parameters = new Parameters()
                {
                    NumberOfWarehouses = parameters.NumberOfWarehouses,
                    NumberOfDistricts = parameters.NumberOfDistricts,
                    CustomersPerDistrict = parameters.CustomersPerDistrict,
                    NumberOfItems = parameters.NumberOfItems,
                    AvoidDeadlocks = parameters.AvoidDeadlocks,
                    InitTaskParallelism = parameters.InitTaskParallelism,
                    IsDebugTest = parameters.IsDebugTest,
                    RandomSeed = parameters.RandomSeed,
                    Segments = parameters.Segments,
                    Partitioning = parameters.Partitioning,
                }
            });

            stopwatch.Stop();
            context.Trace($"InitializeRobot done warehouse {warehouse}): Elapsed={stopwatch.ElapsedMilliseconds} Volume={ops}");
            return ops;
        }
    }
}

