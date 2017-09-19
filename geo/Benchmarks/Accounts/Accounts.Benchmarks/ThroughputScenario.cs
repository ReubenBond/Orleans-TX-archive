using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Accounts.Interfaces;
using GeoBenchmarks.Common.Templates;
using GeoBenchmarks.Common;
using Orleans.Runtime;
using Orleans;
using System.Diagnostics;

namespace Accounts.Benchmarks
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

        public override IEnumerable<string> RateMetrics => Enum.GetNames(typeof(RateCategories));

        public enum RateCategories
        {
            started,
            finished,
            failed,
            exceptions,
            deadline_misses,
            precondition_failures
        }


        public override async Task<IRobot> InitializeRobot(IRobotContext context)
        {
            var robot = new Robot(context, parameters);

            context.Trace("depositing initial money...");

            await robot.DepositInitialMoney(NumRobots);

            context.Trace("done.");

            return robot;
        }


        public class Robot : IRobot
        {
            private readonly IRobotContext context;
            private readonly ThroughputParameters parameters;
            private readonly Guid[] accounts;
            private readonly Random random;

            public Robot(IRobotContext context, ThroughputParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;
                accounts = Initialization.GetAccountList(parameters);
                random = new Random(context.RobotNumber + parameters.RandomSeed);
            }

            public Task DepositInitialMoney(int totalRobots)
            {
                return Initialization.DepositInitialMoney(accounts, totalRobots, context.RobotNumber, 20, parameters.InitialBalance);
            }

            public Task Cleanup()
            {
                return Task.CompletedTask; // no extra cleanup required... perhaps do validation in the future
            }

            public async Task StartNewRequestLoop(IRequestLoopContext requestLoopContext)
            {
                var localrandom = new Random(random.Next());

                var tracer = parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops) ? requestLoopContext : null;

                tracer?.Trace($"Start");

                var Bank = GrainClient.GrainFactory.GetGrain<IBankGrain>(0);
                var stopwatch = new Stopwatch();

                while (!requestLoopContext.CancellationToken.IsCancellationRequested)
                {
                    stopwatch.Restart();
                    TimeSpan time;
                    try
                    {
                        // chose two different accounts at random from the account list
                        // (the destination account is the next in the list).
                        var posAccToWithdrawFrom = localrandom.Next(0, parameters.Accounts);
                        // make sure not to go out of the bounds of the array.
                        var posAccToDepositTo = (posAccToWithdrawFrom + 1) % (parameters.Accounts - 1);

                        requestLoopContext.RecordStarted();

                        tracer?.Trace($"Transfer");

                        if (parameters.Transactional)
                        {
                            await Bank.TryTransferTransactional(accounts[posAccToWithdrawFrom],
                             accounts[posAccToDepositTo], parameters.TransferAmount);
                        }
                        else
                        {
                            await Bank.TryTransferNonTransactional(accounts[posAccToWithdrawFrom],
                             accounts[posAccToDepositTo], parameters.TransferAmount);
                        }

                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < parameters.LatencyLimit)
                        {
                            requestLoopContext.RecordFinished();
                        }

                        // throw away requests that took too long
                        else
                        {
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
                        tracer?.Trace($"Exception {e}");
                        requestLoopContext.RecordFailed();
                    }
                }

            }
        }










    }
}
