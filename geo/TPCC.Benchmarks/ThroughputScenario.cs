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
using GeoBenchmarks.Common.Runtime;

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
            await Initialization.InitTPCC(context, parameters, NumRobots);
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
                var dispatcher = new Dispatcher(parameters, localrandom);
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
                        var result = await dispatcher.Execute(requestLoopContext);
                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds
                        if (result.Successful)
                        {
                            if (time.TotalMilliseconds < parameters.LatencyLimit)
                            {
                                context.Trace($"Transaction {result.TransactionType} finished in {time.TotalMilliseconds}, returning: \n {result.Message}");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordFinished();
                            }
                            // throw away requests that took too long
                            else
                            {
                                context.Trace($"Transaction {result.TransactionType} took too long to finish: {time.TotalMilliseconds} miliseconds");
                                requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                                requestLoopContext.RecordDeadlineFailed();
                                requestLoopContext.RecordFailed();
                            }
                        }
                        else
                        {  // now this only can happen because of a delivery transaction that does not find an order to process at some district.
                            // ToDo: separate from "PreconditionFailed", used also by the new-order transaction aborts.
                            context.Trace($"Transaction {result.TransactionType} Failed in {time.TotalMilliseconds}, caused by exception: {result.Message}");
                            requestLoopContext.RecordPreconditionFailed();
                            requestLoopContext.RecordFinished();
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        tracer?.Trace($" Transaction Canceled");
                        break;
                    }

                    catch (NewOrderException)
                    { // a Grain implementation will catch this kind of exception here.
                        context.Trace($"NewOrder Simulated abort");
                        requestLoopContext.RecordPreconditionFailed();
                        requestLoopContext.RecordFinished();
                    }

                    catch (Exception e)
                    {
                        tracer?.Trace($"Transaction Failed for exception {e}");
                        if (e.InnerException is NewOrderException)
                        { // a transactional implementation will catch this kind of exception here.
                            context.Trace($"NewOrder Simulated abort");
                            requestLoopContext.RecordPreconditionFailed();
                            requestLoopContext.RecordFinished();
                        }
                        else
                        {
                            requestLoopContext.RecordExceptionFailed();
                            requestLoopContext.RecordFailed();
                        }
                            

                        
                    }
                }
        
            }
        }
    }
}
