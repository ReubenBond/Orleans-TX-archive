using System.Threading;
using System.Threading.Tasks;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;
using Test.TransactionsTests;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;
using Tester.TransactionsTests.Runners;

namespace Tester.TransactionsTests.Memory
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class GoldenPathTransactionMemoryExternalTransactionManagerTests : GoldenPathTransactionTestRunner, IClassFixture<GoldenPathTransactionMemoryExternalTransactionManagerTests.Fixture>
    {
        public class Fixture : BaseTestClusterFixture
        {
            private CancellationTokenSource transactionManagerCancellationTokenSource;
            private Task transactionManagerRunTask;

            protected override TestCluster CreateTestCluster()
            {
                var options = new TestClusterOptions();
                options.ClusterConfiguration.UseStartupType<TransactionsStartup>();
                options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider(TransactionTestConstants.StateStorageLogConsistency);
                options.ClusterConfiguration.AddCustomStorageInterfaceBasedLogConsistencyProvider(TransactionTestConstants.CustomStorageLogConsistency);
                options.ClusterConfiguration.AddMemoryStorageProvider(TransactionTestConstants.TransactionStore);
                options.ClusterConfiguration.Globals.Transactions.TransactionServiceFactoryTypeName = typeof(TransactionServiceProxyFactory).AssemblyQualifiedName;
                options.ClientConfiguration.UseMemoryTransactionLog();
                return new TestCluster(options);
            }

            public override void Dispose()
            {
                transactionManagerCancellationTokenSource.Cancel();

                //
                // Wait for the graceful shutdown of the Transaction Manager
                //

                transactionManagerRunTask.GetAwaiter().GetResult();

                transactionManagerRunTask.Dispose();
                transactionManagerCancellationTokenSource.Dispose();

                base.Dispose();
            }

            protected override void OnTestClusterStarted()
            {
                transactionManagerCancellationTokenSource = new CancellationTokenSource();

                transactionManagerRunTask = Task.Run(() =>
                {
                    var host = new TransactionManagerHostBuilder()
                        .UseOrleansClientTransactionService(this.Client)
                        .Build();

                    host.Run(transactionManagerCancellationTokenSource.Token);
                });
            }
        }

        public GoldenPathTransactionMemoryExternalTransactionManagerTests(Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }
    }
}
