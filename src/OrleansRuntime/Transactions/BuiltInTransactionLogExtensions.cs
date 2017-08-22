
using Orleans.Runtime.Configuration;

namespace Orleans.Transactions
{
    /// <summary>
    /// Extension methods for configuring built in Transaction logs 
    /// </summary>
    public static class BuiltInTransactionLogExtensions
    {
        /// <summary>
        /// Configures the transaction manager to use <see cref="MemoryTransactionLogStorage"/>.
        /// </summary>
        /// <param name="config">The cluster configuration.</param>
        public static void UseMemoryTransactionLog(
            this ClusterConfiguration config)
        {
            config.Globals.Transactions.LogStorageTypeName = typeof(MemoryTransactionLogStorage).AssemblyQualifiedName;
        }

        /// <summary>
        /// Configures the transaction manager to use <see cref="MemoryTransactionLogStorage"/>.
        /// </summary>
        /// <param name="config">The client configuration.</param>
        public static void UseMemoryTransactionLog(
            this ClientConfiguration config)
        {
            config.Transactions.LogStorageTypeName = typeof(MemoryTransactionLogStorage).AssemblyQualifiedName;
        }

        /// <summary>
        /// Configures the transaction algorithm to use a transaction manager per grain.
        /// </summary>
        /// <param name="config">The client configuration.</param>
        /// <param name="selectTMByBatchSize">whether to select the TM for each transaction based on batch size</param>
        public static void UsePerGrainTM(
            this ClusterConfiguration config, bool selectTMByBatchSize, bool disableEarlyLockRelease)
        {
            config.Globals.Transactions.PerGrainTM = true;
            config.Globals.Transactions.SelectTMByBatchSize = selectTMByBatchSize;
            config.Globals.Transactions.DisableEarlyLockRelease = disableEarlyLockRelease;
        }
    }
}
