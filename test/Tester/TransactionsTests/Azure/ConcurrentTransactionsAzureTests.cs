using Xunit;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsAzureTests : ConcurrentTransactionsTestRunner, IClassFixture<AzureTransactionsFixture>
    {
        public ConcurrentTransactionsAzureTests(AzureTransactionsFixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }

    }
}
