using Microsoft.VisualStudio.TestTools.UnitTesting;
using Orleans.TestingHost;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnitTests.GrainInterfaces;
using UnitTests.Tester;

namespace UnitTests.TransactionsTests
{
    [TestClass]
    public class BasicTransactionsTests : UnitTestSiloHost
    {

        public BasicTransactionsTests()
            : base(new TestingSiloOptions { StartPrimary = true, StartSecondary = false, StartTransactionService = true })
        {
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task BasicTransactionTest()
        {
            ISimpleTransactionalGrain grain = GrainFactory.GetGrain<ISimpleTransactionalGrain>(0);
            var old = await grain.GetLatest();
            await grain.Add(5);
            Assert.AreEqual(old + 5, await grain.GetLatest());
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task MultiGrainTransactionTest()
        {
            List<ISimpleTransactionalGrain> grains = new List<ISimpleTransactionalGrain>();

            for (int i = 0; i < 5; i++)
            {
                grains.Add(GrainFactory.GetGrain<ISimpleTransactionalGrain>(i));
            }

            ITransactionCoordinatorGrain coordinator = GrainFactory.GetGrain<ITransactionCoordinatorGrain>(0);

            await coordinator.MultiGrainTransaction(grains, 5);

            foreach (var g in grains)
            {
                Assert.AreEqual(5, await g.GetLatest());
            }
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task MultiWriteToSingleGrainTransactionTest()
        {
            List<ISimpleTransactionalGrain> grains = new List<ISimpleTransactionalGrain>();

            for (int i = 0; i < 3; i++)
            {
                grains.Add(GrainFactory.GetGrain<ISimpleTransactionalGrain>(0));
            }

            ITransactionCoordinatorGrain coordinator = GrainFactory.GetGrain<ITransactionCoordinatorGrain>(0);

            await coordinator.MultiGrainTransaction(grains, 5);

            Assert.AreEqual(15, await grains[0].GetLatest());
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task AbortTransactionOnExceptionsTest()
        {
            var grain = GrainFactory.GetGrain<ISimpleTransactionalGrain>(0);
            var coordinator = GrainFactory.GetGrain<ITransactionCoordinatorGrain>(0);

            try
            {
                await coordinator.ExceptionThrowingTransaction(grain);
                Assert.Fail();
            }
            catch (Exception)
            {
            }

            Assert.AreEqual(0, await grain.GetLatest());
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task AbortTransactionOnOrphanCallsTest()
        {
            var grain = GrainFactory.GetGrain<ISimpleTransactionalGrain>(0);
            var coordinator = GrainFactory.GetGrain<ITransactionCoordinatorGrain>(0);

            try
            {
                await coordinator.OrphanCallTransaction(grain);
                Assert.Fail();
            }
            catch (AggregateException e)
            {
                Assert.IsTrue(e.InnerExceptions[0] is OrleansOrphanCallException);
            }

            Assert.AreEqual(0, await grain.GetLatest());
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task AbortReadOnlyTransactionOnWriteTest()
        {
            var grain = GrainFactory.GetGrain<ISimpleTransactionalGrain>(0);
            var coordinator = GrainFactory.GetGrain<ITransactionCoordinatorGrain>(0);
            
            try
            {
                await coordinator.WriteInReadOnlyTransaction(grain);
                Assert.Fail();
            }
            catch (AggregateException e)
            {
                Assert.IsTrue(e.InnerExceptions[0] is OrleansReadOnlyViolatedException);
            }
        }
    }
}
