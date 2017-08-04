using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;

namespace Orleans.Runtime.Configuration
{ 

    /// <summary>
    /// Extension methods for configuration classes specific to OrleansEventSourcing.dll 
    /// </summary>
    public static class LogConsistencyConfigurationExtensions
    {
        /// <summary>
        /// Adds a log consistency provider of type <see cref="Orleans.EventSourcing.LogStorage.LogConsistencyProvider"/>
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="providerName">The provider name.</param>
        public static void AddLogStorageBasedLogConsistencyProvider(
            this ClusterConfiguration config,
            string providerName = "LogStorage")
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));

            config.Globals.RegisterLogConsistencyProvider<EventSourcing.LogStorage.LogConsistencyProvider>(providerName);
        }

        /// <summary>
        /// Adds a log consistency provider of type <see cref="Orleans.EventSourcing.StateStorage.LogConsistencyProvider"/>
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="providerName">The provider name.</param>
        public static void AddStateStorageBasedLogConsistencyProvider(
            this ClusterConfiguration config,
            string providerName = "StateStorage")
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));

            config.Globals.RegisterLogConsistencyProvider<EventSourcing.StateStorage.LogConsistencyProvider>(providerName);
        }

        /// <summary>
        /// Adds a log consistency provider of type <see cref="Orleans.EventSourcing.CustomStorage.LogConsistencyProvider"/>
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="providerName">The provider name.</param>
        /// <param name="numStorageGrains">The number of storage grains to use.</param>
        public static void AddCustomStorageInterfaceBasedLogConsistencyProvider(
            this ClusterConfiguration config,
            string providerName = "LogStorage",
            string primaryCluster = null)
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));

            var properties = new Dictionary<string, string>();

            if (primaryCluster != null)
                properties.Add("PrimaryCluster", primaryCluster);

            config.Globals.RegisterLogConsistencyProvider<EventSourcing.CustomStorage.LogConsistencyProvider>(providerName, properties);
        }

        /// <summary>
        /// Adds a log consistency provider of type <see cref="Orleans.EventSourcing.CustomStorage.LogConsistencyProvider"/>
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="providerName">The provider name.</param>
        /// <param name="numStorageGrains">The number of storage grains to use.</param>
        public static void AddNullLogConsistencyProvider(
            this ClusterConfiguration config,
            string providerName = "NullStorage")
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));

            var properties = new Dictionary<string, string>();

            config.Globals.RegisterLogConsistencyProvider<EventSourcing.NullStorage.LogConsistencyProvider>(providerName, properties);
        }


        /// <summary>
        /// Adds support for Transactional Journaling
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="primaryCluster">Name of primary cluster.</param>
        public static void UseTransactionalJournaling(this ClusterConfiguration config,string primaryCluster = null)
        {
            config.AddCustomStorageInterfaceBasedLogConsistencyProvider(TransactionalJournalingConstants.CustomStorageLogConsistencyProvider, primaryCluster);
        }

        /// <summary>
        /// Adds support for Transactional Journaling to service collection
        /// </summary>
        public static void UseTransactionalJournaling(this IServiceCollection services)
        {
            services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));
            services.AddTransient(typeof(ITransactionalJournaledState2<,>), typeof(TransactionalJournaledState2<,>));
        }
    }
}
