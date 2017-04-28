using System.Threading;
using System.Threading.Tasks;
using Test.TransactionsTests;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;
using Orleans.Runtime.Configuration;
using Orleans.TestingHost;
using Orleans.Transactions;

namespace Tester.TransactionsTests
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

                options.ClusterConfiguration.AddAzureTableStorageProvider(TransactionTestConstants.TransactionStore, TestDefaultConfiguration.DataConnectionString);

                options.ClusterConfiguration.Globals.Transactions.TransactionServiceFactoryTypeName = typeof(TransactionServiceProxyFactory).AssemblyQualifiedName;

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
                    var transactionsConfiguration = new TransactionsConfiguration
                    {
                        LogStorageTypeName = typeof(AzureTransactionLogStorage).AssemblyQualifiedName,
                        LogConnectionString = TestDefaultConfiguration.DataConnectionString
                    };

                    var host = new TransactionManagerHostBuilder()
                        .UseConfiguration(transactionsConfiguration)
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
