using Xunit;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsMemoryTests : ConcurrentTransactionsTestRunner, IClassFixture<MemoryTransactionsFixture>
    {
        public ConcurrentTransactionsMemoryTests(MemoryTransactionsFixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }

    }
}
