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
        public override bool DeactivateAtEnd => true;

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
            requesttimeout,
            acquiretimeout,
            brokenlock,
            preparetimeout,
            failedupgrade,
            cascadingabort,
            exception
        };

        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot();

            await robot.Setup(context, parameters);

            return robot;
        }


        protected override void ValidateCleanup(JObject result, IConductorContext context, Task<string>[] results)
        {
            if (parameters.BenchmarkOperation == BenchmarkOperation.Transfer ||
                parameters.BenchmarkOperation == BenchmarkOperation.ParallelTransfer)
            {

                context.Trace($"Combining transfer history from {results.Length} robots");

                var totalreference = new Dictionary<Guid, int>();
                foreach (var r in results)
                {
                    var changes = JsonConvert.DeserializeObject<Dictionary<Guid, int>>(r.Result);
                    foreach(var kvp in changes)
                    {
                        if (kvp.Value == int.MaxValue)
                        {
                            totalreference.Trash(kvp.Key);
                        }
                        else
                        {
                            totalreference.AddAmount(kvp.Key, kvp.Value);
                        }
                    }
                }

                context.Trace($"Validating balance in {totalreference.Count} accounts");

                // check that we are back to initial value
                int errorsFound = 0;
                foreach (var kvp in totalreference)
                {
                    if (kvp.Value != int.MaxValue && kvp.Value != parameters.InitialBalance)
                    {
                        context.Trace($"ERROR: account {kvp.Key} balance is {kvp.Value} instead of { parameters.InitialBalance})");
                        errorsFound++;
                    }
                }

                if (errorsFound == 0)
                context.Trace($"All account balances are correct.");

                result["validation"] = errorsFound == 0;

                if (errorsFound > 0)
                {
                    result["error"] = "incorrect balances found";
                }
            }
            else
            {
                base.ValidateCleanup(result, context, results);
            }
        }

        public class Robot : IRobot
        {
            private IRobotContext context;
            private Random random;
            private LatencyParameters parameters;
            private Guid[] accounts;
            private Guid[] accountPartition;
            private IRobotContext tracer = null;
            private Dispatcher dispatcher;
            private Dictionary<Guid, int> reference;

            public async Task Setup(IRobotContext context, LatencyParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;

                if (parameters.TraceFlags.Contains(BaseParameters.TraceRequestLoops))
                    tracer = context;

                context.Trace("getting the account list...");

                accounts = Initialization.GetAccountList(parameters);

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

                if (parameters.BenchmarkOperation == BenchmarkOperation.Transfer ||
                    parameters.BenchmarkOperation == BenchmarkOperation.ParallelTransfer)
                {
                    reference = new Dictionary<Guid, int>();
                }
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
                        tracer?.Trace($"Success {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                        context.RecordLatency(nameof(LatencyCategories.ok), (float)sw.Elapsed.TotalMilliseconds);

                        if (reference != null)
                        {
                            reference.AddAmount(accountPartition[posAccToWithdrawFrom], parameters.TransferAmount);
                            reference.AddAmount(accountPartition[posAccToDepositTo], -parameters.TransferAmount);
                            tracer?.Trace($"Record Reference {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                        }
                    }
                    else
                    {
                        tracer?.Trace($"Precondition Failed {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                        context.RecordLatency(nameof(LatencyCategories.preconditionfailed), (float)sw.Elapsed.TotalMilliseconds);
                    }
                }
                catch(OrleansBrokenTransactionLockException)
                {
                    sw.Stop();
                    tracer?.Trace($"Broken Lock {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.brokenlock), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansCascadingAbortException)
                {
                    sw.Stop();
                    tracer?.Trace($"Cascading Abort {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.cascadingabort), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionLockUpgradeException)
                {
                    sw.Stop();
                    tracer?.Trace($"Lock Upgrade Failed {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.failedupgrade), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionLockAcquireTimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace($"Acquire Timeout {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.acquiretimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (OrleansTransactionPrepareTimeoutException)
                {
                    sw.Stop();
                    tracer?.Trace($"Prepare Timeout {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.preparetimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (TimeoutException)
                {
                    sw.Stop();
                    if (reference != null)
                    {
                        reference.Trash(accountPartition[posAccToWithdrawFrom]);
                        reference.Trash(accountPartition[posAccToDepositTo]);
                        tracer?.Trace($"Trash Reference {posAccToWithdrawFrom},{posAccToDepositTo}");
                    }
                    tracer?.Trace($"Request Timeout {posAccToWithdrawFrom}=>{posAccToDepositTo}");
                    context.RecordLatency(nameof(LatencyCategories.requesttimeout), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception e)
                {
                    sw.Stop();
                    if (reference != null)
                    {
                        reference.Trash(accountPartition[posAccToWithdrawFrom]);
                        reference.Trash(accountPartition[posAccToDepositTo]);
                        tracer?.Trace($"Trash Reference {posAccToWithdrawFrom},{posAccToDepositTo}");
                    }
                    tracer?.Trace($"Exception {posAccToWithdrawFrom}=>{posAccToDepositTo}: " + e);
                    context.RecordLatency(nameof(LatencyCategories.exception), (float)sw.Elapsed.TotalMilliseconds);
                }
            }

            public async Task<string> Cleanup()
            {
                context.Trace("checking final money...");

                if (reference != null)
                {
                    await Initialization.CheckFinalMoney(parameters, accounts, parameters.Robots, context.RobotNumber, 10, reference, context.Trace);

                    return  JsonConvert.SerializeObject(reference, FixedRateTemplate.SerializerSettings);
                }
                else
                {
                    return  "ok";
                }

            }
        }
    }
}
