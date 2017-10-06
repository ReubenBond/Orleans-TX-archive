using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Test.TransactionsTests;
using Tester.TransactionsTests.Runners;
using TestExtensions;
using UnitTests.Grains;
using Orleans.Transactions;

namespace Tester.TransactionsTests.Azure
{
    public class AzureTransactionsFixture : BaseAzureTestClusterFixture
    {
        protected override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseTransactionalJournaling();
            options.ClusterConfiguration.UseStartupType<Startup>();
            options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider(TransactionTestConstants.StateStorageLogConsistency);
            options.ClusterConfiguration.AddAzureTableStorageProvider(TransactionTestConstants.TransactionStore, TestDefaultConfiguration.DataConnectionString);
            options.ClusterConfiguration.UseAzureTableTransactionLog(TestDefaultConfiguration.DataConnectionString);

            if (TransactionTestConstants.UsePerGrainTM)
                options.ClusterConfiguration.UsePerGrainTM(TransactionTestConstants.SelectTMByBatchSize, TransactionTestConstants.DisableEarlyLockRelease);

            // below, turn on extra verbose logging as needed
            // when debugging failing tests
            // to see all the details about transactional reads, writes, and contexts
            foreach (var o in options.ClusterConfiguration.Overrides)
            {
                o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("SingleStateTransactionalGrain.TransactionalState", Severity.Verbose2));
                o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("JournaledState", Severity.Verbose2));
                o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("TransactionAgent", Severity.Verbose2));
            }


            return new TestCluster(options);
        }

        public class Startup : TransactionsStartup
        {
            public override IServiceProvider ConfigureServices(IServiceCollection services)
            {
                services.AddTransientKeyedService<string, ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>, AzureTableCustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>>(TransactionTestConstants.CustomStorage);
                services.AddTransientKeyedService<string, ICustomTransactionalStorage<JournaledGrainData2, ValueType>, AzureTableCustomTransactionalStorage<JournaledGrainData2, ValueType>>(TransactionTestConstants.CustomStorage2);
                return base.ConfigureServices(services);
            }
        }
    }
}
