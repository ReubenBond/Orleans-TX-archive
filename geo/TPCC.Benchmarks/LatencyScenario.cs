using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using Orleans;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json.Converters;
using Orleans.Runtime;
using Operations;
using GeoBenchmarks.Common.Templates;
using GeoBenchmarks.Common.Runtime;
using TPCC.Operations;
using Orleans.Transactions;

namespace TPCC.Benchmarks
{
    class LatencyScenario : FixedRateTemplate, IScenarioWithDescriptiveName, IOrleansLogLevels
    {
        public LatencyParameters parameters;
        public TestConfiguration configuration;

        // template parameters  
        public override int NumRobots => parameters.Robots;
        public override double Rate => parameters.Rate;
        public override TimeSpan Duration => TimeSpan.FromSeconds(parameters.Duration);
        public override TimeSpan Warmup => TimeSpan.FromSeconds(parameters.Warmup);
        public override TimeSpan Cooldown => TimeSpan.FromSeconds(parameters.Cooldown);
        public override TimeSpan SetupTimeout => TimeSpan.FromMinutes(60);
        public override TimeSpan RunTimeout => Duration + TimeSpan.FromMinutes(30);
        public override TimeSpan RequestTimeout => TimeSpan.FromMinutes(2);
        public override TimeSpan CleanupTimeout => TimeSpan.FromMinutes(2);
        public override IEnumerable<string> LatencyMetrics => Enum.GetNames(typeof(LatencyCategories));


        public LatencyScenario(LatencyParameters parameters, TestCoordinates coordinates, TestConfiguration configuration)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.SetDefaultRandomSeed(coordinates);
        }

        public string Name => parameters.ToString();

        public IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels => parameters.OrleansLogLevels;

        public enum LatencyCategories
        {
            // successful completion
            ok,

            // unexpected, uncategorized failures
            exception, 

            // transaction failures
            cascadingabort,
            locktimeout,
            preparetimeout,
            requesttimeout,
            failedupgrade,
            acquiretimeout,

            // types of transactions
            NewOrder,
            Payment,
            OrderStatus,
            Delivery,
            StockLevel,

            // application-level failures
            abortedOrder,
            noOrderToDeliver,
            noSuchCustomer,
        };


        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot();

            await robot.Setup(context, parameters);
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
            private IRobotContext context;
            private Random random;
            private LatencyParameters parameters;
            private IRobotContext tracer = null;
            private IRobotContext rltracer = null;
            private Dispatcher dispatcher;

            public Task Setup(IRobotContext context, LatencyParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;

                tracer = context;
                if (parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops))
                    rltracer = context;

                context.Trace("done.");

                random = new Random(context.RobotNumber + parameters.RandomSeed);

                int warehouse = context.RobotNumber % parameters.NumberOfWarehouses;
                int district = random.Next(parameters.NumberOfDistricts);

                dispatcher = new Dispatcher(parameters, random, warehouse, district);

                return Task.CompletedTask;

            }

            public async Task IssueRequest()
            {
                rltracer?.Trace("Issue Request");

                // run the transfer
                var sw = new Stopwatch();
                sw.Start();

                try
                {
                    var result = await dispatcher.SelectAndExecute(context);

                    sw.Stop();

                    if (result.Successful)
                    {
                        rltracer?.Trace("Success");
                        context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);
                        if (result.TransactionType is BenchmarkOperation.NewOrder)
                            context.RecordLatency(nameof(LatencyCategories.NewOrder), (float)sw.Elapsed.TotalMilliseconds);
                        if (result.TransactionType is BenchmarkOperation.Payment)
                            context.RecordLatency(nameof(LatencyCategories.Payment), (float)sw.Elapsed.TotalMilliseconds);
                        if (result.TransactionType is BenchmarkOperation.Delivery)
                            context.RecordLatency(nameof(LatencyCategories.Delivery), (float)sw.Elapsed.TotalMilliseconds);
                        if (result.TransactionType is BenchmarkOperation.OrderStatus)
                            context.RecordLatency(nameof(LatencyCategories.OrderStatus), (float)sw.Elapsed.TotalMilliseconds);
                        if (result.TransactionType is BenchmarkOperation.StockLevel)
                            context.RecordLatency(nameof(LatencyCategories.StockLevel), (float)sw.Elapsed.TotalMilliseconds);
                    }
                    else
                    {
                        tracer?.Trace("Delivery did not find order to process at one or more districts.");
                        context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);
                        context.RecordLatency(nameof(LatencyCategories.noOrderToDeliver), (float)sw.Elapsed.TotalMilliseconds);
                    }
                }
                catch (NewOrderException)
                {
                    sw.Stop();
                    tracer?.Trace("NewOrder user abort exception");
                    context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);
                    context.RecordLatency(nameof(LatencyCategories.NewOrder), (float)sw.Elapsed.TotalMilliseconds);
                    context.RecordLatency(nameof(LatencyCategories.abortedOrder), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (Operations.CustomerList.NoSuchCustomerException)
                {
                    sw.Stop();
                    tracer?.Trace("customer last name not found user abort exception");
                    context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);
                    context.RecordLatency(nameof(LatencyCategories.noSuchCustomer), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansBrokenTransactionLockException)
                {
                    sw.Stop();
                    tracer?.Trace("Lock Timeout");
                    context.RecordLatency(nameof(LatencyCategories.locktimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansCascadingAbortException)
                {
                    sw.Stop();
                    tracer?.Trace("Cascading Abort");
                    context.RecordLatency(nameof(LatencyCategories.cascadingabort), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionPrepareTimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace("Prepare Timeout");
                    context.RecordLatency(nameof(LatencyCategories.preparetimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionLockUpgradeException)
                {
                    tracer?.Trace("Failed Upgrade");
                    context.RecordLatency(nameof(LatencyCategories.failedupgrade), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionLockAcquireTimeoutException)
                {
                    tracer?.Trace("Acquire Timeout");
                    context.RecordLatency(nameof(LatencyCategories.acquiretimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (TimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace("Request Timeout");
                    context.RecordLatency(nameof(LatencyCategories.requesttimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception e)
                {
                    sw.Stop();
                    tracer?.Trace($"Exception {e}");
                    context.RecordLatency(nameof(LatencyCategories.exception), (float)sw.Elapsed.TotalMilliseconds);
                }
            }

            public Task<string> Cleanup()
            {
                return Task.FromResult("ok");
            }
        }
    }
}
