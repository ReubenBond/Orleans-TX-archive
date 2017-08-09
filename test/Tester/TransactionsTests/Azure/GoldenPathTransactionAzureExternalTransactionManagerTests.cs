using System.Threading;
using System.Threading.Tasks;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Tester;

namespace Orleans.Transactions.Tests
{
    [TestCategory("Functional"), TestCategory("Transactions"), TestCategory("Azure")]
    public class GoldenPathTransactionAzureExternalTransactionManagerTests : GoldenPathTransactionTestRunner, IClassFixture<GoldenPathTransactionAzureExternalTransactionManagerTests.Fixture>
    {
        public class Fixture : BaseAzureTestClusterFixture
        {
            private CancellationTokenSource transactionManagerCancellationTokenSource;
            private Task transactionManagerRunTask;

            protected override TestCluster CreateTestCluster()
            {
                var options = new TestClusterOptions();
                options.ClusterConfiguration.UseStartupType<AzureTransactionsFixture.Startup>();
                options.ClusterConfiguration.UseTransactionalJournaling();
                options.ClusterConfiguration.AddStateStorageBasedLogConsistencyProvider(TransactionTestConstants.StateStorageLogConsistency);
                options.ClusterConfiguration.AddAzureTableStorageProvider(TransactionTestConstants.TransactionStore, TestDefaultConfiguration.DataConnectionString);
                options.ClusterConfiguration.Globals.Transactions.TransactionServiceFactoryTypeName = typeof(TransactionServiceProxyFactory).AssemblyQualifiedName;
                options.ClientConfiguration.UseAzureTableTransactionLog(TestDefaultConfiguration.DataConnectionString);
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

        public GoldenPathTransactionAzureExternalTransactionManagerTests(Fixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
            fixture.EnsurePreconditionsMet();
        }
    }
}
