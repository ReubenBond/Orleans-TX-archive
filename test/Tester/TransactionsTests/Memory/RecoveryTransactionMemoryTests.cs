using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using TestExtensions;
using Xunit;
using Xunit.Abstractions;
using Tester.TransactionsTests.Runners;

namespace Tester.TransactionsTests.Memory
{
    [TestCategory("BVT"), TestCategory("Transactions")]
    public class RecoveryTransactionMemoryTests : OrleansTestingBase, IClassFixture<MemoryTransactionsFixture>
    {
        private readonly GrainDeactivationTransactionTestRunner grainDeactivationTestRunner;

        public RecoveryTransactionMemoryTests(MemoryTransactionsFixture fixture, ITestOutputHelper output)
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

        private class TestStartup
        {
            public IServiceProvider ConfigureServices(IServiceCollection services)
            {
                services.AddTransient(typeof(IDeactivatingTransactionState<>), typeof(DeactivatingTransactionState<>));
                return services.BuildServiceProvider();
            }
        }
    }
}
