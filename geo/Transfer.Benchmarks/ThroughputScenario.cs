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
using GeoBenchmarks.Common.Runtime;
using Orleans.Transactions;

namespace Transfer.Benchmarks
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
        public override bool DeactivateAtEnd => true;

        public ThroughputScenario(ThroughputParameters parameters, TestConfiguration configuration, TestCoordinates coordinates)
        {
            this.parameters = parameters;
            this.configuration = configuration;
            parameters.SetDefaultRandomSeed(coordinates);
        }

        public override IEnumerable<string> RateMetrics => Enum.GetNames(typeof(RateCategories));

        public enum RateCategories
        {
            started,
            finished,
            failed,
            preconditionfailed,
            deadlinetimeout,
            requesttimeout,
            acquiretimeout,
            brokenlock,
            preparetimeout,
            failedupgrade,
            cascadingabort,
            exception
        }
 

        public string Name => parameters.ToString();

        public override TestConfiguration Configuration => configuration;

        public IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels => parameters.OrleansLogLevels;

        public override async Task<IRobot> InitializeRobot(IRobotContext context)
        {
            var robot = new Robot(context, parameters, NumRobots);

            context.Trace("depositing initial money...");

            await robot.DepositInitialMoney(context);

            context.Trace("done.");

            return robot;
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
                var dispatcher = new Dispatcher(parameters, localrandom);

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

                    var mypartition = requestLoopContext.RequestLoopNumber + (context.RobotNumber * (parameters.MaxLoad / numRobots));

                    if (mypartition >= parameters.MaxLoad)
                        throw new System.InvalidOperationException("too many request loops");

                    RequestLoopAccounts = Initialization.GetAccountPartition(accounts, parameters.MaxLoad, mypartition).ToArray();

                    if (RequestLoopAccounts.Length != parameters.Accounts / parameters.MaxLoad)
                        throw new System.ArgumentException("Not enough accounts!", "parameters.Accounts");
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
                        var posAccToWithdrawFrom = localrandom.Next(0, RequestLoopAccounts.Length - 1);

                        // make sure not to go out of the bounds of the array.
                        var posAccToDepositTo = posAccToWithdrawFrom + 1;

                        requestLoopContext.Record(nameof(RateCategories.started));

                        tracer?.Trace($"Transfer");

                        var successful = await dispatcher.Execute(
                            parameters.BenchmarkOperation,
                            RequestLoopAccounts[posAccToWithdrawFrom],
                            RequestLoopAccounts[posAccToDepositTo],
                            requestLoopContext);

                        time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // finished if returned within time bounds bounds
                        if (time.TotalMilliseconds < parameters.LatencyLimit)
                        {

                            if (successful)
                            {
                                // context.Trace($"Finished in {time.TotalMilliseconds}.");
                            }
                            else
                            {
                                // context.Trace($"Finished with precondition failure in {time.TotalMilliseconds}; balance was only {successful.Item2}!");
                                requestLoopContext.Record(nameof(RateCategories.preconditionfailed));
                            }

                            // requestLoopContext.RecordFinishedLatency(time.TotalMilliseconds);
                            requestLoopContext.Record(nameof(RateCategories.finished));
                        }

                        // throw away requests that took too long
                        else
                        {
                            // context.Trace($"Failed in {time.TotalMilliseconds} > {parameters.LatencyLimit}");
                            requestLoopContext.Record(nameof(RateCategories.deadlinetimeout));
                            requestLoopContext.Record(nameof(RateCategories.failed));
                        }
                    }
                    catch (OrleansBrokenTransactionLockException)
                    {
                        tracer?.Trace("Broken Lock");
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
