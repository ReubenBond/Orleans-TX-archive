using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class ConcurrentTransactionsMemoryTests : ConcurrentTransactionsTestRunner, IClassFixture<MemoryTransactionsFixture>
    {
        public ConcurrentTransactionsMemoryTests(MemoryTransactionsFixture fixture, ITestOutputHelper output)
            : base(fixture.GrainFactory, output)
        {
        }

        protected override bool VersionZeroRemainsAvailableForReading => false;
    }
}
