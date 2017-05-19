using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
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
    public class GoldenPathTransactionJournaledTests : GoldenPathTransactionTestRunner, IClassFixture<GoldenPathTransactionJournaledTests.Fixture>
    {
        public class Fixture : BaseTestClusterFixture
        {
            protected override TestCluster CreateTestCluster()
            {
                var options = new TestClusterOptions();
                options.ClusterConfiguration.AddMemoryStorageProvider(TransactionTestConstants.TransactionStore);
                options.ClusterConfiguration.UseMemoryTransactionLog();

                // use the state-based log consistency by default
                options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider("Default");

                // load startup type
                options.ClusterConfiguration.UseStartupType<TestStartup>();

                // below, turn on extra verbose logging as needed
                // when debugging failing tests
                // to see all the details about transactional reads, writes, and contexts
                foreach (var o in options.ClusterConfiguration.Overrides)
                {
                    o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("JournaledStateTransactionalGrain", Severity.Verbose2));
                    o.Value.TraceLevelOverrides.Add(new Tuple<string, Severity>("Storage.MemoryStorage", Severity.Verbose2));
                }

                return new TestCluster(options);
            }
        }

        public GoldenPathTransactionJournaledTests(Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output, typeof(UnitTests.Grains.JournaledStateTransactionalGrain).FullName)
        {
        }


        private class TestStartup
        {
            public IServiceProvider ConfigureServices(IServiceCollection services)
            {
                services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));
                return services.BuildServiceProvider();
            }
        }
    }
}
