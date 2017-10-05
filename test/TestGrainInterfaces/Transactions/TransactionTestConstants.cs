
using Orleans.EventSourcing.Transactions;

namespace Test.TransactionsTests
{
    public static class TransactionTestConstants
    {
        // grain implementations
        public const string JournaledStateTransactionalGrainCustomStorage = "UnitTests.Grains.JournaledStateTransactionalGrainCustomStorage";
        public const string JournaledStateTransactionalGrain2CustomStorage = "UnitTests.Grains.JournaledStateTxGrain2CustomStorage";
        public const string JournaledStateTransactionalGrain = "UnitTests.Grains.JournaledStateTransactionalGrain";
        public const string JournaledStateTransactionalGrain2 = "UnitTests.Grains.JournaledStateTxGrain2";
        public const string SingleStateTransactionalGrain = "UnitTests.Grains.SingleStateTransactionalGrain";

        // storage providers
        public const string TransactionStore = "TransactionStore";

        // log-consistency providers
        public const string StateStorageLogConsistency = "StateBasedLogConsistency";

        // custom storage
        public const string CustomStorage = "CustomStorage";
        public const string CustomStorage2 = "CustomStorage2";

        // TM algorithm
        public const bool UsePerGrainTM = true;
        public const bool SelectTMByBatchSize = true;
        public const bool DisableEarlyLockRelease = false;

        public const int MaxCoordinatedTransactions = 8;
    }
}
