using System;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace Orleans.Transactions.Tests
{
    public abstract class TransactionManagerTestRunner : IDisposable
    {
        private readonly ITestOutputHelper output;

        protected abstract ITransactionManager TransactionManager { get; }
        
        protected TransactionManagerTestRunner(ITestOutputHelper output)
        {
            this.output = output;
        }

        [SkippableFact]
        public async Task StartCommitTransaction()
        {
            var id = TransactionManager.StartTransaction(TimeSpan.FromMinutes(1));
            var info = new TransactionInfo(id);
            TransactionManager.CommitTransaction(info);
            await WaitForTransactionCommit(id);
        }

        [SkippableFact]
        public async Task TransactionTimeout()
        {
            var id = TransactionManager.StartTransaction(TimeSpan.FromSeconds(1));
            var info = new TransactionInfo(id);
            await Task.Delay(3000);

            try
            {
                TransactionManager.CommitTransaction(info);
                await WaitForTransactionCommit(id);
                Assert.True(false, "Transaction commit succeeded when it should have timed out");
            }
            catch (OrleansTransactionAbortedException e)
            {
                Assert.True((e is OrleansTransactionTimeoutException) || e.Message == "Transaction presumed to be aborted");
            }
        }

        [SkippableFact]
        public async Task DependentTransaction()
        {
            var id1 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(2));

            var info = new TransactionInfo(id1);
            TransactionManager.CommitTransaction(info);
            await WaitForTransactionCommit(id1);

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);
            TransactionManager.CommitTransaction(info2);
            await WaitForTransactionCommit(id2);
        }

        [SkippableFact]
        public async Task OutOfOrderCommitTransaction()
        {
            var id1 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(2));

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);

            TransactionManager.CommitTransaction(info2);
            OrleansTransactionAbortedException e;
            Assert.True(TransactionManager.GetTransactionStatus(id2, out e) == TransactionStatus.InProgress);

            var info = new TransactionInfo(id1);
            TransactionManager.CommitTransaction(info);

            await WaitForTransactionCommit(id2);
        }

        [SkippableFact]
        public async Task CascadingAbortTransaction()
        {
            var id1 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(1));
            var id2 = TransactionManager.StartTransaction(TimeSpan.FromMinutes(2));

            var info2 = new TransactionInfo(id2);
            info2.DependentTransactions.Add(id1);

            TransactionManager.CommitTransaction(info2);
            OrleansTransactionAbortedException abort;
            Assert.True(TransactionManager.GetTransactionStatus(id2, out abort) == TransactionStatus.InProgress);

            TransactionManager.AbortTransaction(id1, new OrleansTransactionAbortedException(id1));

            try
            {
                await WaitForTransactionCommit(id2);
                Assert.True(false, "Transaction was not aborted");
            }
            catch (OrleansCascadingAbortException e)
            {
                Assert.True(e.TransactionId == id2);
                Assert.True(e.DependentTransactionId == id1);
            }
        }

        private async Task WaitForTransactionCommit(long transactionId)
        {
            TimeSpan timeout = TimeSpan.FromSeconds(15);

            var endTime = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < endTime)
            {
                OrleansTransactionAbortedException e;
                var result = TransactionManager.GetTransactionStatus(transactionId, out e);
                switch (result)
                {
                    case TransactionStatus.Committed:
                        return;
                    case TransactionStatus.Aborted:
                        throw e;
                    case TransactionStatus.Unknown:
                        throw new OrleansTransactionInDoubtException(transactionId);
                    default:
                        Assert.True(result == TransactionStatus.InProgress);
                        await Task.Delay(100);
                        break;
                }
            }

            throw new TimeoutException("Timed out waiting for the transaction to complete");
        }

        public void Dispose()
        {
            (this.TransactionManager as IDisposable)?.Dispose();
        }
    }

}
