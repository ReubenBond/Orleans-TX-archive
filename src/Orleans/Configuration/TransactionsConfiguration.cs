using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    [Serializable]
    public class TransactionsConfiguration
    {
        /// <summary>
        /// Log configuration that controls the persistent storage used for the transaction log.
        /// </summary>
        public enum TransactionLogType
        {
            /// <summary>Store transaction log in memory. 
            /// This option is should only be used for testing because the log has to be durable.</summary>
            Memory,
            /// <summary>AzureTable is used to store transaction log. 
            /// This option should be used in production.</summary>
            AzureTable
        }

        /// <summary>
        /// The LogType attribute controls the persistent storage used for the transaction log.
        /// </summary>
        public TransactionLogType LogType { get; set; }

        /// <summary>
        /// Whether to clear the log on Transaction Service startup. Used primarily for testing purposes
        /// </summary>
        public bool ClearLogOnStartup { get; set; }

        /// <summary>
        /// The number of new Transaction Ids allocated on every write to the log.
        /// To avoid writing to log on every transaction start, transaction Ids are allocated in batches.
        /// </summary>
        public int TransactionIdAllocationBatchSize { get; set; }

        /// <summary>
        /// A new batch of transaction Ids will be automatically allocated if the available ids drop below
        /// this threshold.
        /// </summary>
        public int AvailableTransactionIdThreshold { get; set; }

        /// <summary>
        /// The number of TM Proxies. TM Proxy is the client-addressable object used by the Transaction
        /// Agents to communicate with the Transaction Manager.
        /// </summary>
        public int TransactionManagerProxyCount { get; set; }

        /// <summary>
        /// Azure DataConnectionString for storage connection.
        /// </summary>
        public string DataConnectionString { get; set; }

        public TransactionsConfiguration()
        {
            LogType = TransactionLogType.Memory;
            ClearLogOnStartup = false;
            TransactionManagerProxyCount = 10;
            TransactionIdAllocationBatchSize = 50000;
            AvailableTransactionIdThreshold = 20000;
        }
    }
}
