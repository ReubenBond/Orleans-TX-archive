using System.Threading;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class TransactionManagerMemoryTests : TransactionManagerTestRunner
    {
        public TransactionManagerMemoryTests(ITestOutputHelper output) : base(output)
        {
            var transactionConfiguration = new TransactionsConfiguration();
            ITransactionManager tm = new TransactionManager(new TransactionLog(new MemoryTransactionLogStorage()), transactionConfiguration);
            tm.StartAsync().Wait(CancellationToken.None);
            TransactionManager = tm;
        }

        protected override ITransactionManager TransactionManager { get; }
    }
}
