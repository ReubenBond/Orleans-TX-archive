
using Orleans.EventSourcing.Transactions;

namespace Test.TransactionsTests
{
    public static class TransactionTestConstants
    {
        public const string JournaledStateTransactionalGrain = "UnitTests.Grains.JournaledStateTransactionalGrain";
        public const string SingleStateTransactionalGrain = "UnitTests.Grains.SingleStateTransactionalGrain";
        public const string TransactionStore = "TransactionStore";
        public const int MaxCoordinatedTransactions = 8;
    }
}
