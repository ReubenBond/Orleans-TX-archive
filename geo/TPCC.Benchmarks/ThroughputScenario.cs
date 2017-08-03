using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common.Templates;
using GeoBenchmarks.Common;
using Orleans.Runtime;
using Orleans;
using System.Diagnostics;
using GeoBenchmarks.Operations;
using TPCC.Operations;
using TPCC.Operations.Order;

namespace TPCC.Benchmarks
{
    class ThroughputScenario : LoadRampTemplate, IScenarioWithDescriptiveName
    {
        public ThroughputParameters parameters;

        private TestConfiguration configuration;

        // template parameters
        public override int StartLoad => parameters.StartLoad;
        public override TimeSpan RampDuration => TimeSpan.FromSeconds(parameters.RampDuration);
        public override int MaxLoad => parameters.MaxLoad;
        public override TimeSpan HoldDuration => TimeSpan.FromSeconds(parameters.HoldDuration);
        public override int Resolution => parameters.Resolution;
        public override TimeSpan ThroughputWindow => TimeSpan.FromSeconds(parameters.ThroughputWindow);

        public ThroughputScenario(ThroughputParameters parameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.SetDefaultRandomSeed(coordinates);
        }

        public string Name => parameters.ToString();

        public override TestConfiguration Configuration => configuration;

        public override async Task<IRobot> InitializeRobot(IRobotContext context)
        {
            var robot = new Robot(context, parameters);

            int maxConcurrency = 100;

            context.Trace("InitializeRobot: create warehouses");
            if (!await Initialization.CreateWarehouses(context, parameters)){
                throw new Exception("ThroughputScenario.InitializeRobot: Failed creating warehouses!");
            }
            context.Trace("InitializeRobot: create districts");
            if (!await Initialization.CreateDistricts(context, parameters))
            {
                throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Districts!");
            }
            context.Trace("InitializeRobot: create customers");
            if (!await Initialization.PopulateCustomers(context, parameters, maxConcurrency))
            {
                throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Customers!");
            }
            context.Trace("InitializeRobot: create items");
            if (!await Initialization.PopulateItems(context, parameters, maxConcurrency))
            {
                throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Items!");
            }            
            context.Trace("InitializeRobot: create stock");
            if (!await Initialization.PopulateStock(context, parameters, maxConcurrency))
            {
                throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Stock!");
            }
            context.Trace("Done populating the database acording to TPCC spec.");
            return robot;
        }


        public class Robot : IRobot
        {
            private readonly IRobotContext context;
            private readonly ThroughputParameters parameters;
            private readonly Random random;

            public Robot(IRobotContext context, ThroughputParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;
                random = new Random(context.RobotNumber + parameters.RandomSeed);
            }

            public Task Cleanup()
            {
                return Task.CompletedTask; // no extra cleanup required... perhaps do validation in the future
            }

            public async Task StartNewRequestLoop(IRequestLoopContext requestLoopContext)
            {
                var localrandom = new Random(random.Next());

                var tracer = parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops) ? requestLoopContext : null;

                tracer?.Trace($"robot.StartNewRequestLoop: start!");

                var stopwatch = new Stopwatch();

                while (!requestLoopContext.CancellationToken.IsCancellationRequested)
                {
                    stopwatch.Restart();
                    TimeSpan time;
                    try
                    {
                        requestLoopContext.RecordStarted();

                        tracer?.Trace($"TPCC");

                        var operationsClientContext = OperationsClient.GetContext(parameters.Implementation);

                        IComposedOperation<Tuple<bool, string>> op;

                        if (parameters.BenchmarkOperation == BenchmarkOperation.NewOrder)
                        {
                            // Define the parameters of this new order transaction.

                            //ToDo: now all transactions are local and served by one warehouse.
                            //Change that.
                            bool IsLocal = true;                            
                            string WarehouseId = "W00";
                            // District ID.
                            string DistrictId = WarehouseId + "-D" + localrandom.Next(0, 9).ToString();

                            // Customer ID (concatenate the district Id to a number between 1 and 3000,
                            // and add zero padding to make it four digit.
                            int Constant = 0; //ToDo: read spec 2.6.1 to change this. 
                            string CustomerId = DistrictId + "-C" + Support.NURand(Constant, 1023, 1, 3000).ToString("0000");

                            // Order Lines
                            int OrderLineCount = localrandom.Next(5, 15);
                            List<OrderLine> OrderLines = new List<OrderLine>();
                            DateTime NewOrderDateTime = DateTime.Now;
                            // ToDo: simulate the case of entrying wrong Item Ids (spec 2.4.1.5)
                            for (int i = 0; i < OrderLineCount; i++)
                            {
                                OrderLine OrderLine = new OrderLine();
                                // ToDo: simulate the case where a remote warehouse ID is selected (spec 2.4.1.5)
                                OrderLine.ItemId = WarehouseId + "-I" + Support.NURand(Constant, 8190, 0, 99999).ToString("00000");
                                OrderLine.SupplyingWarehouseId = WarehouseId;
                                OrderLine.Quantity = localrandom.Next(1, 10);
                                OrderLine.EntryDate = NewOrderDateTime;
                                OrderLines.Add(OrderLine);
                            }
                            // create a new order transaction with the parameters just created
                            context.Trace($"Issuing NewOrderTransaction " +
                                $"with WarehouseId {WarehouseId}," +
                                $"DistrictId {DistrictId}," +
                                $"CustomerId {CustomerId}," +
                                $"OrderLineCount {OrderLineCount}," +
                                $"NewOrderDateTime {NewOrderDateTime}," +
                                $"{OrderLineCount} OrderLines," +
                                $".");

                            op = new NewOrder(WarehouseId, DistrictId, CustomerId, OrderLines, IsLocal);
                            context.Trace("New Order: Created New order op to run...");
                        }
                        else
                        {
                            throw new System.ArgumentException("Invalid benchmark operation.", "parameters.BenchmarkOperation");
                        }
                        context.Trace("New Order: wait for operation to succeed");
                        var successful = await operationsClientContext.Perform(op);
                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < parameters.LatencyLimit)
                        {

                            if (successful.Item1)
                            {
                                context.Trace($"New Order Transaction Finished in {time.TotalMilliseconds}," +
                                    $"\n Transaction Type: {parameters.BenchmarkOperation} returned with: {successful.Item2}");
                            }
                            else
                            {
                                context.Trace($"New Order Transaction Finished with errors. Failure in {time.TotalMilliseconds}; exception trace:  {successful.Item2}!");
                                requestLoopContext.RecordExceptionFailed();
                            }

                            //requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                            requestLoopContext.RecordFinished();
                        }

                        // throw away requests that took too long
                        else
                        {
                            context.Trace($"Failed in {time.TotalMilliseconds} > {parameters.LatencyLimit}");
                            requestLoopContext.RecordDeadlineFailed();
                            requestLoopContext.RecordFailed();
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        tracer?.Trace($"Canceled");
                        break;
                    }

                    catch (Exception e)
                    {
                        tracer?.Trace($"Failed for exception {e}");
                        requestLoopContext.RecordExceptionFailed();
                        requestLoopContext.RecordFailed();
                    }
                }
        }
        }
    }
}
