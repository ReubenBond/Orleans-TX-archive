
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    public interface ITransactionStartService
    {
        Task<StartTransactionsResponse> StartTransactions(List<TimeSpan> timeouts);
    }

    public interface ITransactionCommitService
    {
        Task<CommitTransactionsResponse> CommitTransactions(List<TransactionInfo> transactions, HashSet<TransactionId> queries);
        Task AbortTransaction(TransactionId transactionId, OrleansTransactionAbortedException reason);
    }

    public interface ITransactionManagerService : ITransactionStartService , ITransactionCommitService
    {
    }

    public interface ITransactionServiceFactory
    {
        Task<ITransactionStartService> GetTransactionStartService();
        Task<ITransactionCommitService> GetTransactionCommitService();
    }

    [Serializable]
    public abstract class TransactionManagerResponse
    {
        public TransactionId ReadOnlyTransactionId { get; set; }
        public TransactionId AbortLowerBound { get; set; }
    }

    [Serializable]
    public struct CommitResult
    {
        public bool Success { get; set; }

        public OrleansTransactionAbortedException AbortingException { get; set; }
    }

    [Serializable]
    public class CommitTransactionsResponse : TransactionManagerResponse
    {
        public Dictionary<TransactionId, CommitResult> CommitResult { get; set; }
    }

    [Serializable]
    public class StartTransactionsResponse : TransactionManagerResponse
    {
        public List<TransactionId> TransactionId { get; set; }
    }
}
