using System.Threading;
using Orleans.Serialization;
using TestExtensions;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    // TODO: skip if not azure - check is in tester for some reason.. - jbragg
    [TestCategory("Functional"), TestCategory("Azure"), TestCategory("Transactions")]
    public class TransactionManagerAzureTests : TransactionManagerTestRunner
    {
        public TransactionManagerAzureTests(ITestOutputHelper output) : base(output)
        {
            var transactionConfiguration = new TransactionsConfiguration
            {
                LogConnectionString = TestDefaultConfiguration.DataConnectionString
            };
            SerializationManager serializationManager = SerializationTestEnvironment.InitializeWithDefaults().SerializationManager;
            ITransactionManager tm = new TransactionManager(new TransactionLog(new AzureTransactionLogStorage(serializationManager, transactionConfiguration)), transactionConfiguration);
            tm.StartAsync().Wait(CancellationToken.None);
            TransactionManager = tm;
        }

        protected override ITransactionManager TransactionManager { get; }
    }
}
