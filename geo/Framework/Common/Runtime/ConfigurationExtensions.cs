using Microsoft.Extensions.DependencyInjection;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.EventSourcing.CustomStorage;
using Orleans.Runtime;
using Orleans.Runtime.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans.Serialization;

namespace GeoBenchmarks.Common.Runtime
{
    public static class ConfigurationExtensions
    {

        public static void AddSiloAgentBootstrapProvider(this ClusterConfiguration configuration)
        {
            configuration.Globals.RegisterBootstrapProvider<SiloAgent>(SiloAgent.ProviderName);

        }

        public static void AddSimulationStorageProvider(
            this ClusterConfiguration configuration,
            string providerName = "FaultyMemoryStore")
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));
         
            configuration.Globals.RegisterStorageProvider<SimulationStorageProvider>(providerName, new Dictionary<string, string>());
        }

       
        public static void AddSimulationLogConsistencyProvider(
            this ClusterConfiguration config,
            string providerName = "SimulationLogConsistency",
            int delayMilliseconds = 0)
        {
            if (string.IsNullOrWhiteSpace(providerName)) throw new ArgumentNullException(nameof(providerName));

            var properties = new Dictionary<string, string>
            {
                { SimulationLogConsistencyProvider.DelayMillisecondsPropertyName, delayMilliseconds.ToString() },
            };

            config.Globals.RegisterLogConsistencyProvider<SimulationLogConsistencyProvider>(providerName, properties);
        }

      
        public static void UseSimulationTransactionLog(
            this ClusterConfiguration config)
        {
            config.Globals.Transactions.LogStorageTypeName = typeof(SimulationTransactionLogStorage).AssemblyQualifiedName;
        }


        public static void AddSimulationTransactionalStorageProvider(this IServiceCollection services, string storageName)
        {
            services.AddTransientKeyedService<string, ICustomTransactionalStorageFactory,SimulationTransactionalStorageFactory>(storageName);
        }

        private class SimulationTransactionalStorageFactory : ICustomTransactionalStorageFactory
        {
            public SimulationTransactionalStorageFactory(Factory<string,Logger> loggerFactory, SerializationManager serializationManager)
            {
                this.loggerFactory = loggerFactory;
                this.serializationManager = serializationManager;
            }
            private Factory<string, Logger> loggerFactory;
            private SerializationManager serializationManager;
            public ICustomTransactionalStorage<S, E> Create<S, E>(string logIdentity) where S : class, new()
            {
                return new SimulationTransactionalStorage<S, E>(loggerFactory, logIdentity, serializationManager);
            }

            public ITransactionalStateStorage<S> CreateState<S>(string logIdentity) where S : class, new()
            {
                return new SimulationTransactionalStateStorage<S>(loggerFactory, logIdentity, serializationManager);
            }
        }
    }
}
