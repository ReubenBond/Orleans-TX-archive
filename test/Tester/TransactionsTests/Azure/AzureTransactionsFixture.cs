using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Test.TransactionsTests;
using Tester.TransactionsTests.Runners;
using TestExtensions;

namespace Tester.TransactionsTests.Azure
{
    public class AzureTransactionsFixture : BaseAzureTestClusterFixture
    {
        protected override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseStartupType<TransactionsStartup>();
            options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider(TransactionTestConstants.StateStorageLogConsistency);
            options.ClusterConfiguration.AddCustomStorageInterfaceBasedLogConsistencyProvider(TransactionTestConstants.CustomStorageLogConsistency);
            options.ClusterConfiguration.AddAzureTableStorageProvider(TransactionTestConstants.TransactionStore, TestDefaultConfiguration.DataConnectionString);
            options.ClusterConfiguration.UseAzureTableTransactionLog(TestDefaultConfiguration.DataConnectionString);
            return new TestCluster(options);
        }
    }
}
