using System;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;
using Test.TransactionsTests;
using TestExtensions;

namespace Tester.TransactionsTests
{
    public class MemoryTransactionsFixture : BaseTestClusterFixture
    {
        protected override TestCluster CreateTestCluster()
        {
            var options = new TestClusterOptions();
            options.ClusterConfiguration.UseStartupType<TransactionsStartup>();
            options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider("Default");
            options.ClusterConfiguration.AddMemoryStorageProvider(TransactionTestConstants.TransactionStore);
            options.ClusterConfiguration.UseMemoryTransactionLog();

            // below, turn on extra verbose logging as needed
            // when debugging failing tests
            // to see all the details about transactional reads, writes, and contexts
            foreach (var o in options.ClusterConfiguration.Overrides)
            {
                o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("SingleStateTransactionalGrain.TransactionalState", Severity.Verbose2));
            }

            return new TestCluster(options);
        }
    }
}
