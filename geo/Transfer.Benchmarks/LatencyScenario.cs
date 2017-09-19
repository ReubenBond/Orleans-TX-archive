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
using Transfer.Operations.Bank;
using GeoBenchmarks.Common.Runtime;
using Orleans.Transactions;

namespace Transfer.Benchmarks
{
    class LatencyScenario : FixedRateTemplate, IScenarioWithDescriptiveName, IOrleansLogLevels
    {
        public LatencyParameters parameters;

        // template parameters  
        public override int NumRobots => parameters.Robots;
        public override double Rate => parameters.Rate;
        public override TimeSpan Duration => TimeSpan.FromSeconds(parameters.Duration);
        public override TimeSpan Warmup => TimeSpan.FromSeconds(parameters.Warmup);
        public override TimeSpan Cooldown => TimeSpan.FromSeconds(parameters.Cooldown);
        public override TimeSpan SetupTimeout => TimeSpan.FromMinutes(1);
        public override TimeSpan RunTimeout => Duration + TimeSpan.FromMinutes(5);
        public override TimeSpan RequestTimeout => TimeSpan.FromMinutes(3);
        public override TimeSpan CleanupTimeout => TimeSpan.FromMinutes(1);
        public override IEnumerable<string> LatencyMetrics => Enum.GetNames(typeof(LatencyCategories));

        public IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels => parameters.OrleansLogLevels;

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
            cascadingabort,
            locktimeout,
            preparetimeout,
            requesttimeout,
            exception
        };

        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot();

            await robot.Setup(context, parameters);

            return robot;
        }



        public class Robot : IRobot
        {
            private IRobotContext context;
            private Random random;
            private LatencyParameters parameters;
            private Guid[] accountPartition;
            private IRobotContext tracer = null;
            private Dispatcher dispatcher;

            public async Task Setup(IRobotContext context, LatencyParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;

                if (parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops))
                    tracer = context;

                context.Trace("getting the account list...");

                var accounts = Initialization.GetAccountList(parameters);

                if (parameters.AvoidContention)
                {
                    accountPartition = Initialization.GetAccountPartition(accounts, parameters.Robots, context.RobotNumber).ToArray();
                }
                else
                {
                    accountPartition = accounts;
                }

                // Ensure we have enough accounts for the scenario to complete correctly.
                if (accountPartition.Length < 1)
                {
                    throw new System.ArgumentException("not enough accounts", "parameters.Robots");
                }


                context.Trace("depositing initial money...");

                await Initialization.DepositInitialMoney(parameters, accounts, parameters.Robots, context.RobotNumber, 10, parameters.InitialBalance, context.Trace);

                context.Trace("done.");

                // create random generator for local use during the test
                random = new Random(parameters.RandomSeed + context.RobotNumber);

                dispatcher = new Dispatcher(parameters, random);
            }

            public async Task IssueRequest()
            {
                // chose two different accounts at random from the account list
                // (the destination account is the next in the list).
                var posAccToWithdrawFrom = random.Next(0, accountPartition.Length - 1);

                // make sure not to go out of the bounds of the array.
                var posAccToDepositTo = posAccToWithdrawFrom + 1;

                tracer?.Trace("Issue Request");

                // run the transfer
                var sw = new Stopwatch();
                sw.Start();

                try
                {
                    var successful = await dispatcher.Execute(
                            parameters.BenchmarkOperation,
                            accountPartition[posAccToWithdrawFrom],
                            accountPartition[posAccToDepositTo],
                            context
                        );

                    sw.Stop();

                    if (successful)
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
                catch(OrleansBrokenTransactionLockException)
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
                catch (TimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace("Request Timeout");
                    context.RecordLatency(nameof(LatencyCategories.requesttimeout), (float)sw.Elapsed.TotalMilliseconds);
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

                return Task.CompletedTask;

            }

        }
    }
}
