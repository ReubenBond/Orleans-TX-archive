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
using Orleans.Runtime.Transactions;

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

                services.AddTransientKeyedService<string, ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>, AzureTableCustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>>(TransactionTestConstants.CustomStorage);
                return base.ConfigureServices(services);
            }
        }
    }
}
