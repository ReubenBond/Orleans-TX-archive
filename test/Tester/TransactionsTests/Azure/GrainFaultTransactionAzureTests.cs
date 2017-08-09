using Xunit;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    [TestCategory("Functional"), TestCategory("Transactions"), TestCategory("Azure")]
    public class GrainFaultTransactionAzureTests : GrainFaultTransactionTestRunner, IClassFixture<AzureTransactionsFixture>
    {
        public GrainFaultTransactionAzureTests(AzureTransactionsFixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
            fixture.EnsurePreconditionsMet();
        }
    }
}
