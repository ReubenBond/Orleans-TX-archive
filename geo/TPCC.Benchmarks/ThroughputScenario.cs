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
            var robot = new Robot(context, parameters, NumRobots);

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
                if (!await Initialization.CreateDistricts(context, parameters))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Districts!");
                }
                context.Trace("InitializeRobot: create customers");
                if (!await Initialization.PopulateCustomersAndHistory(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Customers!");
                }
         
                context.Trace("InitializeRobot: create items and stock");
                if (!await Initialization.PopulateItemsAndStock(context, parameters, maxConcurrency, NumRobots))
                {
                    throw new Exception("ThroughputScenario.InitializeRobot: Failed populating Stock and items!");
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

            return robot;
        }


        public class Robot : IRobot
        {
            private readonly IRobotContext context;
            private readonly ThroughputParameters parameters;
            private readonly Random random;
            private readonly int numRobots;

            public Robot(IRobotContext context, ThroughputParameters parameters, int numRobots)
            {
                this.context = context;
                this.numRobots = numRobots;
                this.parameters = parameters;
                random = new Random(context.RobotNumber + parameters.RandomSeed);
            }

            public Task Cleanup()
            {
                return Task.CompletedTask; // no extra cleanup required... perhaps do validation in the future
            }

            BenchmarkOperation getTPCCTransaction(ThroughputParameters parameters, Random localrandom)
            {
                if (!parameters.IsTpccWorkload)
                    return parameters.BenchmarkOperation;

                // use the mix defined in the TPCC spec, section 5.2.5.7
                int randomNumber = localrandom.Next(0, 100);
                if (randomNumber <= 42) // 42% of payment transactions
                    return BenchmarkOperation.Payment;
                if (randomNumber <= 88) // 46% of new order transactions
                    return BenchmarkOperation.NewOrder;
                if (randomNumber <= 92) // 4% of orderstatus
                    return BenchmarkOperation.OrderStatus;
                if (randomNumber <= 96) // 4 % of delivery transactions
                    return BenchmarkOperation.Delivery;
                // 4% of stock level transactions.
                return BenchmarkOperation.StockLevel;
            }
            public async Task StartNewRequestLoop(IRequestLoopContext requestLoopContext)
            {
                var localrandom = new Random(random.Next());
                int Constant = 0; //ToDo: read spec 2.6.1 to change this. We use 0 for experiments and 1 for db population.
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
                        Tuple<bool, string> IsSuccesful;
                        //ToDo: now all transactions are local and served by one warehouse.
                        string WarehouseId = "W00";

                        BenchmarkOperation TransactionType = getTPCCTransaction(parameters, localrandom);

                        switch (TransactionType)
                        {
                            // RUNNING NEW ORDER TRANSACTION
                            case BenchmarkOperation.NewOrder:
                                // Define the parameters of this new order transaction.
                                bool IsLocal = true; // as there is a single warehouse.
                                // District ID.
                                string DistrictId = WarehouseId + "-D" + localrandom.Next(0, parameters.NumberOfDistricts).ToString();
                                // Customer ID (concatenate the district Id to a number between 1 and 3000,
                                // and add zero padding to make it four digit.
                                string CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, localrandom, Constant, DistrictId);
                                // Order Lines
                                DateTime NewOrderDateTime = DateTime.Now;
                                List<OrderLine> OrderLines = OrderUtils.CreateOrderLines(context, 0, localrandom, parameters.IsDebugTest, parameters.NumberOfItems, 1, WarehouseId, DistrictId, CustomerId, NewOrderDateTime);

                                if (parameters.commentsOn)
                                {
                                    context.Trace($"Issuing NewOrderTransaction " +
                                        $"with WarehouseId {WarehouseId}," +
                                        $"DistrictId {DistrictId}," +
                                        $"CustomerId {CustomerId}," +
                                        $"OrderLineCount {OrderLines.Count}," +
                                        $"NewOrderDateTime {NewOrderDateTime}," +
                                        $".");
                                    foreach (OrderLine o in OrderLines)
                                    {
                                        context.Trace($"OrderLine: {o.ItemId}, OrderLineId {o.OrderLineId}, Quantity {o.Quantity}, SupplyingWarehouseId {o.SupplyingWarehouseId}, EntryDate {o.EntryDate}");
                                    }
                                }
                                // create a new order transaction with the parameters just created
                                op = new NewOrder(WarehouseId, DistrictId, CustomerId, OrderLines, IsLocal, parameters.NumberOfItems / parameters.ItemGrainBuckets, 0);
                                context.Trace("New Order: Created New order op to run...");
                                break;

                            case BenchmarkOperation.Payment:
                                // RUNNING PAYMENT TRANSACTION
                                DistrictId = WarehouseId + "-D" + localrandom.Next(0, parameters.NumberOfDistricts).ToString();

                                // ToDo: get the client ID by last name 60% of the times, and from a remote warehouse 15% of the time.

                                CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, localrandom, Constant, DistrictId);
                                double AmountPayed = (double)localrandom.Next(1, 5000);
                                DateTime PaymentDate = DateTime.Now;
                                IsLocal = true; // TODO: change this when we suppport multiple warehouses.
                                op = new Payment{
                                    WarehouseId = WarehouseId,
                                    DistrictId= DistrictId,
                                    CustomerId= CustomerId,
                                    Amount = AmountPayed,
                                    PaymentDate=  PaymentDate,
                                     IsLocal = IsLocal};

                                if (parameters.commentsOn)
                                {
                                    context.Trace($"Issuing PAYMENT transaction " +
                                        $"with WarehouseId {WarehouseId}," +
                                        $"DistrictId {DistrictId}," +
                                        $"CustomerId {CustomerId}," +
                                        $"AmountPayed {AmountPayed}," +
                                        $"PaymentDate {PaymentDate}," +
                                        $"{IsLocal} IsLocal," +
                                        $".");

                                    context.Trace("Created Payment transaction to run...");
                                }
                                break;
                            case BenchmarkOperation.OrderStatus:
                                // RUNNING ORDER STATUS TRANSACTION
                                DistrictId = WarehouseId + "-D" + localrandom.Next(0, parameters.NumberOfDistricts).ToString();
                                CustomerId = Support.generateRandomCustomerId(parameters.IsDebugTest, parameters.CustomersPerDistrict, localrandom, Constant, DistrictId);
                                op = new OrderStatus
                                {
                                    CustomerId = CustomerId
                                };
                                context.Trace($"Created Order Status transactopn op to run for client {CustomerId}...");
                                break;
                            case BenchmarkOperation.Delivery:
                                // RUNNING DELIVERY TRANSACTION
                                op = new Delivery
                                {
                                    WarehouseId = WarehouseId,
                                    DeliveryDateTime = DateTime.Now,
                                    CarrierId = random.Next(0, 9).ToString().PadLeft(Support.carrierStringSize, '0'),
                                    NumberOfDistricts = parameters.NumberOfDistricts
                                };
                                context.Trace($"Created Delivery transaction op to run...");
                                break;
                            case BenchmarkOperation.StockLevel:
                                // RUNNING STOCK LEVEL TRANSACTION
                                var districtId = Support.createDistrictId(context.RobotNumber % parameters.NumberOfDistricts, WarehouseId);
                                var threshold = localrandom.Next(10, 20);
                                op = new StockLevel
                                {
                                    WarehouseId = WarehouseId,
                                    DistrictId = districtId,
                                    Threshold = threshold
                                };
                                context.Trace($"Created Stock Level transaction op to run with WarehouseId = {WarehouseId}, DistrictId = {districtId}, Threshold = {threshold} ...");
                                break;
                            default:
                                throw new System.ArgumentException($"Invalid benchmark operation.", $"parameters.BenchmarkOperation: {parameters.BenchmarkOperation}");
                        }
                    

                        context.Trace($"ThroughputScenario: wait for operation {parameters.BenchmarkOperation} to succeed");
                        var successful = await operationsClientContext.Perform(op);
                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds


                        if (successful.Item1)
                        {
                            if (time.TotalMilliseconds < parameters.LatencyLimit)
                            {
                                context.Trace($"{parameters.BenchmarkOperation} Transaction Finished in {time.TotalMilliseconds}, returning: \n {successful.Item2}");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordFinished();
                            }
                            // throw away requests that took too long
                            else
                            {
                                context.Trace($"Transaction Type: {parameters.BenchmarkOperation} took too long to finish: {time.TotalMilliseconds} miliseconds");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordDeadlineFailed();
                                requestLoopContext.RecordFailed();
                            }
                        }
                        else
                        {
                            context.Trace($"Transaction Type: {parameters.BenchmarkOperation} Failed in {time.TotalMilliseconds}, caused by exception: {successful.Item2}");
                            requestLoopContext.RecordExceptionFailed();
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
