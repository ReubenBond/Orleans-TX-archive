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
                    int maxconcurrency = parameters.InitParallelism / NumRobots;
                    context.Trace($"InitializeRobot: " +
                        $"Warehouses={parameters.NumberOfWarehouses} " +
                        $"Districts={parameters.NumberOfDistricts} " +
                        $"CustomersPerDistrict={parameters.CustomersPerDistrict} " +
                        $"Items={parameters.NumberOfItems} " +
                        $"Debug={parameters.IsDebugTest} " +
                        $"EstimatedVolume={volume} EstimatedSpan={volume / maxconcurrency}");

                    var stopwatch = new System.Diagnostics.Stopwatch();
                    stopwatch.Start();
                    int operations = 0;

                    var operationsContext = Dispatcher.GetOperationsContext(parameters);
                    var initparms = new Parameters()
                    {
                        NumberOfWarehouses = parameters.NumberOfWarehouses,
                        NumberOfDistricts = parameters.NumberOfDistricts,
                        CustomersPerDistrict = parameters.CustomersPerDistrict,
                        NumberOfItems = parameters.NumberOfItems,
                        AvoidDeadlocks = parameters.AvoidDeadlocks,
                        InitParallelism = parameters.InitParallelism,
                        IsDebugTest = parameters.IsDebugTest,
                        RandomSeed = parameters.RandomSeed,
                        Segments = parameters.Segments,
                        Partitioning = parameters.Partitioning,
                    }; ;

                    operations += await operationsContext.Perform(new Init()
                    {
                        InitItems = true,
                        Offset = 0,
                        Length = 0,
                        Parameters = initparms,
                    });

                    context.Trace($"InitializeRobot (items): Elapsed={stopwatch.ElapsedMilliseconds} Volume={operations}");

                    for (int offset = 0; offset < parameters.NumberOfWarehouses; offset += parameters.InitLength)
                    {
                        operations += await operationsContext.Perform(new Init()
                        {
                            InitItems = false,
                            Offset = offset,
                            Length = Math.Min(parameters.NumberOfWarehouses - offset, parameters.InitLength),
                            Parameters = new Parameters()
                            {
                                NumberOfWarehouses = parameters.NumberOfWarehouses,
                                NumberOfDistricts = parameters.NumberOfDistricts,
                                CustomersPerDistrict = parameters.CustomersPerDistrict,
                                NumberOfItems = parameters.NumberOfItems,
                                AvoidDeadlocks = parameters.AvoidDeadlocks,
                                InitParallelism = parameters.InitParallelism,
                                IsDebugTest = parameters.IsDebugTest,
                                RandomSeed = parameters.RandomSeed,
                                Segments = parameters.Segments,
                                Partitioning = parameters.Partitioning,
                            }
                        });

                        context.Trace($"InitializeRobot (offset={offset}): Elapsed={stopwatch.ElapsedMilliseconds} Volume={operations}");
                    }
                }
                else
                    context.Trace($"InitializeRobot :{context.RobotNumber}: Initialization is disabled. Nothing to do here.");
            }
        }
    }
}

