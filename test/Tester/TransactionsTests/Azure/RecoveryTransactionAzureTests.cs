using System.Threading.Tasks;
using Tester.TransactionsTests.Runners;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests.Azure
{
    [TestCategory("Functional"), TestCategory("Transactions"), TestCategory("Azure")]
    public class RecoveryTransactionAzureTests : OrleansTestingBase, IClassFixture<AzureTransactionsFixture>
    {
        private readonly GrainDeactivationTransactionTestRunner grainDeactivationTestRunner;

        public RecoveryTransactionAzureTests(AzureTransactionsFixture fixture, ITestOutputHelper output)
        {
            this.grainDeactivationTestRunner = new GrainDeactivationTransactionTestRunner(fixture.GrainFactory, output);
        }

        [Fact]
        public Task SingleState_SingleGrainReadTransaction()
        {
            return grainDeactivationTestRunner.SingleGrainReadTransaction();
        }

        [Fact]
        public Task SingleState_SingleGrainWriteTransaction()
        {
            return grainDeactivationTestRunner.SingleGrainWriteTransaction();
        }

        [Fact]
        public Task SingleState_MultiGrainWriteTransaction_DeactivateAfterCall()
        {
            return grainDeactivationTestRunner.MultiGrainWriteTransaction_DeactivateAfterCall();
        }

        [Fact]
        public Task SingleState_MultiGrainWriteTransaction_DeactivateAfterPrepare()
        {
            return grainDeactivationTestRunner.MultiGrainWriteTransaction_DeactivateAfterPerpare();
        }

        [Fact]
        public Task SingleState_MultiGrainWriteTransaction_DeactivateAfterCommit()
        {
            return grainDeactivationTestRunner.MultiGrainWriteTransaction_DeactivateAfterCommit();
        }
    }
}
