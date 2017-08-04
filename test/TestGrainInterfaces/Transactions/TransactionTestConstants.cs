
using Orleans.EventSourcing.Transactions;

namespace Test.TransactionsTests
{
    public static class TransactionTestConstants
    {
        // grain implementations
        public const string JournaledStateTransactionalGrainCustomStorage = "UnitTests.Grains.JournaledStateTransactionalGrainCustomStorage";
        public const string JournaledStateTransactionalGrain = "UnitTests.Grains.JournaledStateTransactionalGrain";
        public const string JournaledStateTransactionalGrain2 = "UnitTests.Grains.JournaledStateTransactionalGrain2";
        public const string SingleStateTransactionalGrain = "UnitTests.Grains.SingleStateTransactionalGrain";

        // storage providers
        public const string TransactionStore = "TransactionStore";

        // log-consistency providers
        public const string StateStorageLogConsistency = "StateBasedLogConsistency";

        // custom storage
        public const string CustomStorage = "CustomStorage";

        // TM algorithm
        public const bool UsePerGrainTM = false;

        public const int MaxCoordinatedTransactions = 8;
    }
}
