using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Test.TransactionsTests;
using TestExtensions;

namespace Tester.TransactionsTests
{
    public class AzureTransactionsFixture : BaseAzureTestClusterFixture
    {
        protected override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseStartupType<TransactionsStartup>();
            options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider("Default");
            options.ClusterConfiguration.AddAzureTableStorageProvider(TransactionTestConstants.TransactionStore, TestDefaultConfiguration.DataConnectionString);
            options.ClusterConfiguration.UseAzureTableTransactionLog(TestDefaultConfiguration.DataConnectionString);
            return new TestCluster(options);
        }
    }
}
