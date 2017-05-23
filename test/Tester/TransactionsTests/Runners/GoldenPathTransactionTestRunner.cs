using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orleans;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Xunit;
using Xunit.Abstractions;

namespace Tester.TransactionsTests
{
    public abstract class GoldenPathTransactionTestRunner : TransactionTestRunnerBase
    {
      
        protected GoldenPathTransactionTestRunner(IGrainFactory grainFactory, ITestOutputHelper output, string grainClass = null)
        : base(grainFactory, output, grainClass) { }

    
        [SkippableFact]
        public virtual async Task SingleGrainReadTransaction()
        {
            const int expected = 0;

            ITransactionTestGrain grain = RandomTestGrain();
            int actual = await grain.Get();
            Assert.Equal(expected, actual);
        }

        [SkippableFact]
        public virtual async Task SingleGrainWriteTransaction()
        {
            const int delta = 5;
            ITransactionTestGrain grain = RandomTestGrain();
            int original = await grain.Get();
            await grain.Add(delta);
            int expected = original + delta;
            int actual = await grain.Get();
            Assert.Equal(expected, actual);
        }

        [SkippableFact]
        public virtual async Task MultiGrainWriteTransaction()
        {
            const int expected = 5;
            const int grainCount = TransactionTestConstants.MaxCoordinatedTransactions;

            List<ITransactionTestGrain> grains =
                Enumerable.Range(0, grainCount)
                    .Select(i => RandomTestGrain())
                    .ToList();

            ITransactionCoordinatorGrain coordinator = this.grainFactory.GetGrain<ITransactionCoordinatorGrain>(Guid.NewGuid());

            await coordinator.MultiGrainAdd(grains, expected);

            foreach (var grain in grains)
            {
                int actual = await grain.Get();
                Assert.Equal(5, actual);
            }
        }

        [SkippableFact]
        public virtual async Task MultiGrainReadWriteTransaction()
        {
            const int delta = 5;
            const int grainCount = TransactionTestConstants.MaxCoordinatedTransactions;

            List<ITransactionTestGrain> grains =
                Enumerable.Range(0, grainCount)
                    .Select(i => RandomTestGrain())
                    .ToList();

            ITransactionCoordinatorGrain coordinator = this.grainFactory.GetGrain<ITransactionCoordinatorGrain>(Guid.NewGuid());

            await coordinator.MultiGrainSet(grains, delta);
            await coordinator.MultiGrainDouble(grains);

            int expected = delta + delta;
            foreach (var grain in grains)
            {
                int actual = await grain.Get();
                Assert.Equal(expected, actual);
            }
        }

        [SkippableFact]
        public virtual async Task MultiWriteToSingleGrainTransaction()
        {
            const int delta = 5;
            const int concurrentWrites = 3;

            ITransactionTestGrain grain = RandomTestGrain();
            List<ITransactionTestGrain> grains = Enumerable.Repeat(grain, concurrentWrites).ToList();

            ITransactionCoordinatorGrain coordinator = this.grainFactory.GetGrain<ITransactionCoordinatorGrain>(Guid.NewGuid());

            await coordinator.MultiGrainAdd(grains, delta);

            int expected = delta * concurrentWrites;
            int actual = await grains[0].Get();
            Assert.Equal(expected, actual);
        }
    }
}
