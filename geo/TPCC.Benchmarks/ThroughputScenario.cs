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


            if (context.RobotNumber == 0)
            {
                context.Trace("setting log levels...");
                await Initialization.SetLogLevels(parameters, context.Trace);
            }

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
                        var successful = await Dispatcher.Execute(context, parameters, localrandom);
                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds


                        if (successful.Item1)
                        {
                            if (time.TotalMilliseconds < parameters.LatencyLimit)
                            {
                                context.Trace($"Transaction finished in {time.TotalMilliseconds}, returning: \n {successful.Item2}");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordFinished();
                            }
                            // throw away requests that took too long
                            else
                            {
                                context.Trace($"Transaction took too long to finish: {time.TotalMilliseconds} miliseconds");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordDeadlineFailed();
                                requestLoopContext.RecordFailed();
                            }
                        }
                        else
                        {
                            context.Trace($"Transaction Failed in {time.TotalMilliseconds}, caused by exception: {successful.Item2}");
                            requestLoopContext.RecordPreconditionFailed();
                            requestLoopContext.RecordFailed();
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        tracer?.Trace($"Canceled");
                        break;
                    }

                    catch (NewOrderException)
                    {
                        context.Trace($"NewOrder Simulated abort");
                        requestLoopContext.RecordPreconditionFailed();
                        requestLoopContext.RecordFailed();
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
