using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Transactions;
using System.Threading;

namespace UnitTests.TransactionsTests
{
    /// <summary>
    /// Tests for operation of Orleans SiloInstanceManager using AzureStore - Requires access to external Azure storage
    /// </summary>
    [TestClass]
    public class TransactionManagerTests
    {
        private static ITransactionManager tm;

        // Use ClassInitialize to run code before running the first test in the class
        [ClassInitialize]
        public static void ClassInitialize(TestContext testContext)
        {
            var config = new TransactionsConfiguration();
            tm = new TransactionManager(config);
            tm.Start();
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task StartCommitTransactionTest()
        {
            var id = tm.StartTransaction(TimeSpan.FromMinutes(1));
            var info = new TransactionInfo(id);
            await tm.CommitTransaction(info);
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task TransactionTimeoutTest()
        {
            var id = tm.StartTransaction(TimeSpan.FromSeconds(1));
            var info = new TransactionInfo(id);
            Thread.Sleep(3000);

            try
            {
                await tm.CommitTransaction(info);
                Assert.Fail("Transaction commit succeeded when it should have timed out");
            }
            catch (OrleansTransactionAbortedException e)
            {
                Assert.IsTrue((e is OrleansTransactionTimeoutException) || e.Message == "Transaction presumed to be aborted");
            }
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task DependentTransactionTest()
        {
            var id1 = tm.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = tm.StartTransaction(TimeSpan.FromMinutes(2));

            var info = new TransactionInfo(id1);
            await tm.CommitTransaction(info);

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);
            await tm.CommitTransaction(info2);
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task OutOfOrderCommitTransactionTest()
        {
            var id1 = tm.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = tm.StartTransaction(TimeSpan.FromMinutes(2));

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);
            Task t = tm.CommitTransaction(info2);
            Assert.IsFalse(t.IsCompleted);

            var info = new TransactionInfo(id1);
            await tm.CommitTransaction(info);

            await t;
        }

        [TestMethod, TestCategory("BVT"), TestCategory("Nightly"), TestCategory("Transactions")]
        public async Task CascadingAbortTransactionTest()
        {
            var id1 = tm.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = tm.StartTransaction(TimeSpan.FromMinutes(2));

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);
            Task t = tm.CommitTransaction(info2);
            Assert.IsFalse(t.IsCompleted);

            tm.AbortTransaction(id1, new OrleansTransactionAbortedException(id1));

            try
            {
                await t;
                Assert.Fail("Transaction was not aborted");
            }
            catch (OrleansCascadingAbortException e)
            {
                Assert.IsTrue(e.TransactionId == id2);
                Assert.IsTrue(e.DependentTransactionId == id1);
            }
        }
    }
}
