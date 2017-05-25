using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsAzureTests : ConcurrentTransactionsTestRunner, IClassFixture<AzureTransactionsFixture>
    {
        public ConcurrentTransactionsAzureTests(AzureTransactionsFixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }

        protected override bool VersionZeroRemainsAvailableForReading => false;
    }
}
