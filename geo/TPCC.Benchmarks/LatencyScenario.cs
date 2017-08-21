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
using GeoBenchmarks.Operations;
using GeoBenchmarks.Common.Templates;

namespace TPCC.Benchmarks
{
    class LatencyScenario : FixedRateTemplate, IScenarioWithDescriptiveName
    {
        public LatencyParameters parameters;

        // template parameters  
        public override int NumRobots => parameters.Robots;
        public override double Rate => parameters.Rate;
        public override TimeSpan Duration => TimeSpan.FromSeconds(parameters.Duration);
        public override TimeSpan Warmup => TimeSpan.FromSeconds(parameters.Warmup);
        public override TimeSpan Cooldown => TimeSpan.FromSeconds(parameters.Cooldown);
        public override TimeSpan SetupTimeout => TimeSpan.FromMinutes(1);
        public override TimeSpan RunTimeout => Duration + TimeSpan.FromMinutes(1);
        public override TimeSpan RequestTimeout => TimeSpan.FromMinutes(1);
        public override TimeSpan CleanupTimeout => TimeSpan.FromMinutes(1);
        public override IEnumerable<string> LatencyMetrics => Enum.GetNames(typeof(LatencyCategories));


        public LatencyScenario(LatencyParameters parameters, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            parameters.SetDefaultRandomSeed(coordinates);
        }

        public string Name => parameters.ToString();

        public enum LatencyCategories
        {
            ok,
            preconditionfailed,
            timeout,
            exception
        };



        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot();

            await robot.Setup(context, parameters);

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
            private IRobotContext context;
            private Random random;
            private LatencyParameters parameters;
            private IRobotContext tracer = null;

            public async Task Setup(IRobotContext context, LatencyParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;

                if (parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops))
                    tracer = context;

                if (context.RobotNumber == 0)
                {
                    context.Trace("setting log levels...");
                    await Initialization.SetLogLevels(parameters, context.Trace);
                }

                context.Trace("done.");

                random = new Random(context.RobotNumber + parameters.RandomSeed);

            }

            public async Task IssueRequest()
            {
                tracer?.Trace("Issue Request");

                // run the transfer
                var sw = new Stopwatch();
                sw.Start();

                try
                {
                    var successful = await Dispatcher.Execute(context, parameters, random);

                    sw.Stop();

                    if (successful.Item1)
                    {
                        tracer?.Trace("Success");
                        context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);
                    }
                    else
                    {
                        tracer?.Trace("Precondition Failed");
                        context.RecordLatency(nameof(LatencyCategories.preconditionfailed), (float)sw.Elapsed.TotalMilliseconds);
                    }
                }
                catch (TimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace("Timeout exception");
                    context.RecordLatency(nameof(LatencyCategories.timeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception)
                {
                    sw.Stop();
                    tracer?.Trace("Exception");
                    context.RecordLatency(nameof(LatencyCategories.exception), (float)sw.Elapsed.TotalMilliseconds);
                }
            }

            public Task Cleanup()
            {
                // could do time-intensive work here.. e.g. validate results
                // but we don't in this scenario
                return Task.CompletedTask;
            }
        }
    }
}
