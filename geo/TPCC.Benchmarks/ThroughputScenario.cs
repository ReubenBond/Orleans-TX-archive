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
using Operations;
using TPCC.Operations;
using TPCC.Operations.Order;
using GeoBenchmarks.Common.Runtime;
using Orleans.Transactions;

namespace TPCC.Benchmarks
{
    class ThroughputScenario : LoadRampTemplate, IScenarioWithDescriptiveName, IOrleansLogLevels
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

        // timeout for robot setup
        public override TimeSpan SetupTimeout => TimeSpan.FromMinutes(120);  

        // timeout for experiment
        public override TimeSpan RunTimeout => RampDuration + HoldDuration + Cooldown + TimeSpan.FromMinutes(15); 

        // timeout for shutting down request loops
        public override TimeSpan RequestLoopShutdownTimeout => TimeSpan.FromMinutes(1);  

        // timeout for cleanup
        public override TimeSpan CleanupTimeout => TimeSpan.FromMinutes(15);


        public override IEnumerable<string> RateMetrics => Enum.GetNames(typeof(RateCategories));

        public enum RateCategories
        {
            // types of transactions
            NewOrder,
            Payment,
            OrderStatus,
            Delivery,
            StockLevel,

            // overall stats
            started,
            finished,
            failed,

            // unexpected, uncategorized failures
            exception,

            // application-level failures
            abortedOrder,
            noOrderToDeliver,
            noSuchCustomer,

            // operation counts
            storageOperation,
            composedOperation,

            // transaction failures
            deadlinetimeout,
            requesttimeout,
            acquiretimeout,
            brokenlock,
            preparetimeout,
            failedupgrade,
            cascadingabort,
        }



        public ThroughputScenario(ThroughputParameters parameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.SetDefaultRandomSeed(coordinates);
        }

        public string Name => parameters.ToString();

        public override TestConfiguration Configuration => configuration;

        public IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels => parameters.OrleansLogLevels;

        public override async Task<IRobot> InitializeRobot(IRobotContext context)
        {
            var robot = new Robot(context, parameters, NumRobots);
            await Initialization.InitTPCC(context, parameters, NumRobots, configuration);
            return robot;
        }

        protected override Task Prologue(IConductorContext context)
        {
            int volume = parameters.NumberOfWarehouses * parameters.NumberOfDistricts * (parameters.NumberOfItems + 5 * parameters.CustomersPerDistrict);
            int maxconcurrency = parameters.InitTaskParallelism / NumRobots;

            context.Trace($"InitializeRobot: EstimatedVolume={volume} EstimatedSpan={volume / maxconcurrency}");

            return Task.CompletedTask;
        }


        public class Robot : IRobot
        {
            private readonly IRobotContext context;
            private readonly ThroughputParameters parameters;
            private readonly Random random;
            private readonly int numRobots;
            private readonly List<int> warehouses;

            public Robot(IRobotContext context, ThroughputParameters parameters, int numRobots)
            {
                this.context = context;
                this.numRobots = numRobots;
                this.parameters = parameters;
                random = new Random(context.RobotNumber + parameters.RandomSeed);

                // each robot has the same number of warehouses, must be enough to cover all of them
                warehouses = new List<int>();
                for(int i = 0; i <= parameters.NumberOfWarehouses / numRobots; i++)
                {
                    warehouses.Add((context.RobotNumber + i) % parameters.NumberOfWarehouses);
                }
            }

            public Task Cleanup()
            {
                return Task.CompletedTask; // no extra cleanup required... perhaps do validation in the future
            }



            public async Task StartNewRequestLoop(IRequestLoopContext requestLoopContext)
            {
                var localrandom = new Random(random.Next());
                var warehouse = warehouses[requestLoopContext.RequestLoopNumber % warehouses.Count];
                var district = (requestLoopContext.RequestLoopNumber / warehouses.Count) % parameters.NumberOfDistricts;
                var dispatcher = new Dispatcher(parameters, localrandom, warehouse, district);
                var tracer = requestLoopContext;
                var rltracer = parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops) ? requestLoopContext : null;

                rltracer?.Trace($"robot.StartNewRequestLoop: start!");

                var stopwatch = new Stopwatch();

                while (!requestLoopContext.CancellationToken.IsCancellationRequested)
                {
                    stopwatch.Restart();
                    TimeSpan time;
                    try
                    {
                        requestLoopContext.Record(nameof(RateCategories.started));
                        rltracer?.Trace($"TPCC");
                        var result = await dispatcher.SelectAndExecute(requestLoopContext).WithCancellation(requestLoopContext.CancellationToken);
                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        requestLoopContext.Record(nameof(RateCategories.storageOperation), result.StorageOperations);
                        requestLoopContext.Record(nameof(RateCategories.composedOperation), result.ComposedOperations);

                        // finished if returned within time bounds bounds
                        if (result.Successful)
                        {
                            if (time.TotalMilliseconds < parameters.LatencyLimit)
                            {
                                rltracer?.Trace($"Transaction {result.TransactionType} finished in {time.TotalMilliseconds}, returning: \n {result.Message}");
                                requestLoopContext.Record(nameof(RateCategories.finished));

                                if (result.TransactionType is BenchmarkOperation.NewOrder)
                                    requestLoopContext.Record(nameof(RateCategories.NewOrder));
                                if (result.TransactionType is BenchmarkOperation.Payment)
                                    requestLoopContext.Record(nameof(RateCategories.Payment));
                                if (result.TransactionType is BenchmarkOperation.Delivery)
                                    requestLoopContext.Record(nameof(RateCategories.Delivery));
                                if (result.TransactionType is BenchmarkOperation.OrderStatus)
                                    requestLoopContext.Record(nameof(RateCategories.OrderStatus));
                                if (result.TransactionType is BenchmarkOperation.StockLevel)
                                    requestLoopContext.Record(nameof(RateCategories.StockLevel));
                            }
                            // throw away requests that took too long
                            else
                            {
                                tracer?.Trace($"Transaction {result.TransactionType} took too long to finish: {time.TotalMilliseconds} miliseconds");
                                requestLoopContext.Record(nameof(RateCategories.failed));
                                requestLoopContext.Record(nameof(RateCategories.deadlinetimeout));
                            }
                        }
                        else
                        { 
                            // acceptable failure due to precondition
                            rltracer?.Trace($"Transaction {result.TransactionType} did not succeed {result.Message}");
                            requestLoopContext.Record(nameof(RateCategories.noOrderToDeliver));
                            requestLoopContext.Record(nameof(RateCategories.finished));
                        }
                    }
                    catch (NewOrderException)
                    {
                        rltracer?.Trace($"Transaction NewOrder aborted");
                        requestLoopContext.Record(nameof(RateCategories.abortedOrder));
                        requestLoopContext.Record(nameof(RateCategories.finished));
                        requestLoopContext.Record(nameof(RateCategories.NewOrder));
                    }
                    catch (Operations.CustomerList.NoSuchCustomerException)
                    {
                        rltracer?.Trace("customer last name not found user abort exception");
                        requestLoopContext.Record(nameof(RateCategories.noSuchCustomer));
                        requestLoopContext.Record(nameof(RateCategories.finished));
                    }
                    catch (OrleansBrokenTransactionLockException e)
                    {
                        tracer?.Trace($"Broken Lock {e.Message}");
                        requestLoopContext.Record(nameof(RateCategories.brokenlock));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (OrleansCascadingAbortException)
                    {
                        tracer?.Trace("Cascading Abort");
                        requestLoopContext.Record(nameof(RateCategories.cascadingabort));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (OrleansTransactionPrepareTimeoutException)
                    {
                        tracer?.Trace("Prepare Timeout");
                        requestLoopContext.Record(nameof(RateCategories.preparetimeout));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (OrleansTransactionLockUpgradeException)
                    {
                        tracer?.Trace("Failed Upgrade");
                        requestLoopContext.Record(nameof(RateCategories.failedupgrade));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (OrleansTransactionLockAcquireTimeoutException)
                    {
                        tracer?.Trace("Acquire Timeout");
                        requestLoopContext.Record(nameof(RateCategories.acquiretimeout));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (TimeoutException)
                    {
                        tracer?.Trace("Request Timeout");
                        requestLoopContext.Record(nameof(RateCategories.requesttimeout));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                    catch (OperationCanceledException)
                    {
                        tracer?.Trace($"Canceled");
                        break;
                    }
                    catch (Exception e)
                    {
                        // always trace exceptions
                        requestLoopContext.Trace($"Failed for exception {e}");
                        requestLoopContext.Record(nameof(RateCategories.exception));
                        requestLoopContext.Record(nameof(RateCategories.failed));
                    }
                }
        
            }
        }
    }
}
