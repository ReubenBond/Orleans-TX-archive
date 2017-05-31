
using Orleans.EventSourcing.Transactions;

namespace Test.TransactionsTests
{
    public static class TransactionTestConstants
    {
        // grain implementations
        public const string JournaledStateTransactionalGrainCustomStorage = "UnitTests.Grains.JournaledStateTransactionalGrainCustomStorage";
        public const string JournaledStateTransactionalGrain = "UnitTests.Grains.JournaledStateTransactionalGrain";
        public const string SingleStateTransactionalGrain = "UnitTests.Grains.SingleStateTransactionalGrain";

        // storage providers
        public const string TransactionStore = "TransactionStore";

        // log-consistency providers
        public const string StateStorageLogConsistency = "StateBasedLogConsistency";
        public const string CustomStorageLogConsistency = "CustomStorageLogConsistency";


        public const int MaxCoordinatedTransactions = 8;
    }
}
