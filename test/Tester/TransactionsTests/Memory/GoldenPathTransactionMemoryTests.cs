using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;
using System;
using Test.TransactionsTests;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class GoldenPathTransactionMemoryTests : GoldenPathTransactionTestRunner, IClassFixture<GoldenPathTransactionMemoryTests.Fixture>
    {
        public class Fixture : BaseTestClusterFixture
        {
            protected override TestCluster CreateTestCluster()
            {
                var options = new TestClusterOptions();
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

        public GoldenPathTransactionMemoryTests(Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }
    }
}
