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

namespace Transfer.Benchmarks
{
    class LatencyScenario : FixedRateTemplate, IScenarioWithDescriptiveName, IScenarioWithTracing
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
            success,
            failure
        };


        public IEnumerable<KeyValuePair<string, Severity>> GetLogLevels()
        {
            if (parameters.TraceFlags.Contains(BaseParameters.TraceTransactionalState))
            {
                yield return new KeyValuePair<string, Severity>("AccountGrain.storageAdaptor", Severity.Verbose3);
            }
        }

        public override async Task<IRobot> CreateRobot(IRobotContext context)
        {
            var robot = new Robot();

            await robot.Setup(context, parameters);

            return robot;
        }


        public class Robot : IRobot
        {
            public IRobotContext context;
            public Random random;
            public LatencyParameters parameters;
            public Guid[] accounts;

            public async Task Setup(IRobotContext context, LatencyParameters parameters)
            {
                this.context = context;
                this.parameters = parameters;

                context.Trace("getting the account list...");

                accounts = Initialization.GetAccountList(parameters);

                context.Trace("depositing initial money...");

                await Initialization.DepositInitialMoney(parameters, accounts, parameters.Robots, context.RobotNumber, 20, parameters.InitialBalance);

                context.Trace("done.");

                // create random generator for local use during the test
                random = new Random(parameters.RandomSeed + context.RobotNumber);
            }

            public async Task IssueRequest()
            {
                // chose two different accounts at random from the account list
                // (the destination account is the next in the list).
                var posAccToWithdrawFrom = random.Next(0, parameters.Accounts);
                // make sure not to go out of the bounds of the array.
                var posAccToDepositTo = (posAccToWithdrawFrom + 1) % (parameters.Accounts - 1);

                // run the transfer
                var sw = new Stopwatch();
                sw.Start();

                try
                {
                    if (parameters.Transactional)
                    {
                        var operationsClientContext = OperationsClient.GetContext(GrainImplementations.TransactionalState);
                        var op = new AccountToAccountTransfer { From = accounts[posAccToDepositTo], To = accounts[posAccToDepositTo], Amount = parameters.TransferAmount };
                        await operationsClientContext.Perform(op);
                    }
                    else
                    {
                        var operationsClientContext = OperationsClient.GetContext(GrainImplementations.Grain);
                        var op = new AccountToAccountTransfer { From = accounts[posAccToDepositTo], To = accounts[posAccToDepositTo], Amount = parameters.TransferAmount };
                        await operationsClientContext.Perform(op);
                    }
                    
                    sw.Stop();
                    context.RecordLatency(nameof(LatencyCategories.success), (float)sw.Elapsed.TotalMilliseconds);
                }
                catch (Exception)
                {
                    sw.Stop();
                    context.RecordLatency(nameof(LatencyCategories.failure), (float)sw.Elapsed.TotalMilliseconds);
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
