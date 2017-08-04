using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Orleans.Runtime.Transactions;
using Orleans.TestingHost;
using Orleans.Transactions;
using Test.TransactionsTests;
using TestExtensions;
using Tester.TransactionsTests.Runners;
using UnitTests.Grains;

namespace Tester.TransactionsTests.Memory
{
    public class MemoryTransactionsFixture : BaseTestClusterFixture
    {
        protected override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseStartupType<Startup>();
            options.ClusterConfiguration.UseTransactionalJournaling();
            options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider(TransactionTestConstants.StateStorageLogConsistency);
            options.ClusterConfiguration.AddMemoryStorageProvider(TransactionTestConstants.TransactionStore);
            options.ClusterConfiguration.UseMemoryTransactionLog();

            // below, turn on extra verbose logging as needed
            // when debugging failing tests
            // to see all the details about transactional reads, writes, and contexts
            foreach (var o in options.ClusterConfiguration.Overrides)
            {
                //o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("SingleStateTransactionalGrain.TransactionalState", Severity.Verbose2));
                //o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("JournaledStateTransactionalGrain.data", Severity.Verbose2));
                //o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("JournaledStateTransactionalGrain2.data", Severity.Verbose2));
                //o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("TransactionAgent", Severity.Verbose2));
            }

            return new TestCluster(options);
        }

        public class Startup : TransactionsStartup
        {
            public override IServiceProvider ConfigureServices(IServiceCollection services)
            {
                if (TransactionTestConstants.UsePerGrainTM)
                {
                    services.UsePerGrainTM();
                }
                else
                {
                    services.UseSingleTM();
                }

                services.AddTransientKeyedService<string, ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>, MemoryCustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>>(TransactionTestConstants.CustomStorage);
                return base.ConfigureServices(services);
            }
        }
    }
}
