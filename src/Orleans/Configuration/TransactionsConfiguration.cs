using Orleans.Runtime.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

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

        /// <summary>
        /// TransactionsConfiguration constructor.
        /// </summary>
        public TransactionsConfiguration()
        {
            LogType = TransactionLogType.Memory;
            ClearLogOnStartup = false;
            TransactionManagerProxyCount = 10;
            TransactionIdAllocationBatchSize = 50000;
            AvailableTransactionIdThreshold = 20000;
        }

        /// <summary>
        /// Load this configuration from xml element.
        /// </summary>
        /// <param name="xmlElement"></param>
        public void Load(XmlElement child)
        {
            foreach (XmlNode node in child.ChildNodes)
            {
                switch (node.LocalName)
                {
                    case "LogType":
                        this.LogType = GetLogType(node.Value);
                        break;
                    case "ClearLogOnStartup":
                        this.ClearLogOnStartup = ConfigUtilities.ParseBool(node.Value,
                            "Invalid boolean value for the ClearLogOnStartup element");
                        break;
                    case "TransactionIdAllocationBatchSize":
                        this.TransactionIdAllocationBatchSize = ConfigUtilities.ParseInt(node.Value,
                            "Invalid boolean value for the TransactionIdAllocationBatchSize element");
                        break;
                    case "AvailableTransactionIdThreshold":
                        this.AvailableTransactionIdThreshold = ConfigUtilities.ParseInt(node.Value,
                            "Invalid boolean value for the AvailableTransactionIdThreshold element");
                        break;
                    case "TransactionManagerProxyCount":
                        this.TransactionManagerProxyCount = ConfigUtilities.ParseInt(node.Value,
                            "Invalid boolean value for the TransactionManagerProxyCount element");
                        break;
                    case "DataConnectionString":
                        this.DataConnectionString = node.Value;
                        break;
                }
            }
        }

        private TransactionLogType GetLogType(string type)
        {
            if (type.Equals("Memory", StringComparison.InvariantCultureIgnoreCase))
            {
                return TransactionLogType.Memory;
            }

            if (type.Equals("AzureTable", StringComparison.InvariantCultureIgnoreCase))
            {
                return TransactionLogType.AzureTable;
            }

            throw new FormatException(string.Format("Invalid value {0} for TransactionLogType", type));
        }

    }
}
