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

                    var operationsContext = Dispatcher.GetOperationsContext(parameters);

                    var stopwatch = new System.Diagnostics.Stopwatch();
                    stopwatch.Start();

                    await operationsContext.Perform(new Init()
                    {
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
                            Segments = parameters.Segments
                        }
                    });

                    stopwatch.Stop();

                    context.Trace($"InitializeRobot: Elapsed={stopwatch.ElapsedMilliseconds} EstimatedSpeed={volume / (maxconcurrency * stopwatch.Elapsed.TotalMilliseconds)}");
                }
                else
                    context.Trace($"InitializeRobot :{context.RobotNumber}: Initialization is disabled. Nothing to do here.");
            }
        }
    }
}

