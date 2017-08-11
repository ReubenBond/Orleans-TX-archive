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
using Transfer.Operations.Bank;
using GeoBenchmarks.Operations;
using Accounts.Interfaces;
using Accounts.Grains;

namespace Transfer.Benchmarks
{
    class ThroughputScenario : LoadRampTemplate, IScenarioWithDescriptiveName, IScenarioWithTracing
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

            context.Trace("depositing initial money...");

            await robot.DepositInitialMoney(context);

            context.Trace("done.");

            return robot;
        }

        public IEnumerable<KeyValuePair<string, Severity>> GetLogLevels()
        {
            if (parameters.TraceFlags.Contains(BaseParameters.TraceTransactionAgent))
            {
                yield return new KeyValuePair<string, Severity>("TransactionAgent", Severity.Verbose2);
            }

            if (parameters.TraceFlags.Contains(BaseParameters.TraceTransactionParticipants))
            {
                yield return new KeyValuePair<string, Severity>("JournaledStateTransactionalGrain.data", Severity.Verbose2);
                yield return new KeyValuePair<string, Severity>("JournaledStateTransactionalGrain2.data", Severity.Verbose2);
            }
        }

        public class Robot : IRobot
        {
            private readonly IRobotContext context;
            private readonly ThroughputParameters parameters;
            private readonly Guid[] accounts;
            private readonly Random random;
            private readonly int numRobots;

            public Robot(IRobotContext context, ThroughputParameters parameters, int numRobots)
            {
                this.context = context;
                this.parameters = parameters;
                this.numRobots = numRobots;
                accounts = Initialization.GetAccountList(parameters);
                random = new Random(context.RobotNumber + parameters.RandomSeed);
            }

            public Task DepositInitialMoney(IRobotContext context)
            {
                return Initialization.DepositInitialMoney(parameters, accounts, numRobots, context.RobotNumber, 100, parameters.InitialBalance, context.Trace);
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

                var stopwatch = new Stopwatch();

                Guid[] RequestLoopAccounts;

                if (parameters.AvoidContention)
                {
                    // Ensure we have enough accounts for the scenario to complete correctly.
                    if ((parameters.MaxLoad * 2) > parameters.Accounts)
                    {
                        throw new System.ArgumentException("Need 2 * Accounts for the bank account scenario.", "parameters.MaxLoad");
                    }

                    var mypartition = requestLoopContext.RequestLoopNumber + (context.RobotNumber * numRobots);

                    if (mypartition >= parameters.MaxLoad)
                        throw new System.InvalidOperationException("too many request loops");

                    RequestLoopAccounts = Initialization.GetAccountPartition(accounts, parameters.MaxLoad, mypartition).ToArray();
                }
                else
                {
                    RequestLoopAccounts = accounts;
                }

                while (!requestLoopContext.CancellationToken.IsCancellationRequested)
                {
                    stopwatch.Restart();
                    TimeSpan time;
                    try
                    {
                        // chose two different accounts at random from the account list
                        // (the destination account is the next in the list).
                        var posAccToWithdrawFrom = localrandom.Next(0, RequestLoopAccounts.Length);

                        // make sure not to go out of the bounds of the array.
                        var posAccToDepositTo = (posAccToWithdrawFrom + 1) % (RequestLoopAccounts.Length - 1);

                        requestLoopContext.RecordStarted();

                        tracer?.Trace($"Transfer");

                        var successful = await Dispatcher.Execute(
                            parameters.BenchmarkOperation,
                            RequestLoopAccounts[posAccToWithdrawFrom],
                            RequestLoopAccounts[posAccToDepositTo],
                            parameters
                        );

                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < parameters.LatencyLimit)
                        {

                            if (successful.Item1)
                            {
                                // context.Trace($"Finished in {time.TotalMilliseconds}.");
                            }
                            else
                            {
                                // context.Trace($"Finished with precondition failure in {time.TotalMilliseconds}; balance was only {successful.Item2}!");
                                requestLoopContext.RecordPreconditionFailed();
                            }

                            //requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                            requestLoopContext.RecordFinished();
                        }

                        // throw away requests that took too long
                        else
                        {
                            // context.Trace($"Failed in {time.TotalMilliseconds} > {parameters.LatencyLimit}");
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
