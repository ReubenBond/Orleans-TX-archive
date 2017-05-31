using Tester.TransactionsTests.Runners;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests.Azure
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
