using Tester.TransactionsTests.Runners;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests.Memory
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
