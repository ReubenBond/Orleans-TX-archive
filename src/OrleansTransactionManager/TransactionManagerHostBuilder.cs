using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Runtime;

namespace Orleans.Transactions
{
    /// <summary>
    /// <see cref="ITransactionManagerHostBuilder"/> implementation to build up a <see cref="TransactionManagerHost"/> instance.
    /// </summary>
    public class TransactionManagerHostBuilder : ITransactionManagerHostBuilder
    {
        private readonly List<Action<IServiceCollection>> configureServicesDelegates = new List<Action<IServiceCollection>>();

        private bool built;

        private TransactionsConfiguration transactionsConfiguration;

        private Type transactionServiceType;

        /// <inheritdoc />
        public ITransactionManagerHostBuilder ConfigureServices(Action<IServiceCollection> configureServices)
        {
            if (configureServices == null)
            {
                throw new ArgumentNullException(nameof(configureServices));
            }

            this.configureServicesDelegates.Add(configureServices);

            return this;
        }

        /// <inheritdoc />
        public ITransactionManagerHostBuilder UseConfiguration(TransactionsConfiguration transactionsConfiguration)
        {
            if (transactionsConfiguration == null)
            {
                throw new ArgumentNullException(nameof(transactionsConfiguration));
            }

            this.transactionsConfiguration = transactionsConfiguration;

            return this;
        }

        /// <inheritdoc />
        public ITransactionManagerHostBuilder UseTransactionService<T>() where T : ITransactionService
        {
            transactionServiceType = typeof(T);

            return this;
        }

        /// <inheritdoc />
        public ITransactionManagerHost Build()
        {
            if (this.built)
            {
                throw new InvalidOperationException($"{nameof(this.Build)} may only be called once per {nameof(TransactionManagerHostBuilder)} instance.");
            }

            if (this.transactionsConfiguration == null)
            {
                throw new InvalidOperationException("Transactions configuration was not provided.");
            }

            if (this.transactionServiceType == null)
            {
                throw new InvalidOperationException("TransactionService was not provided.");
            }

            // Configure the container.
            var services = new ServiceCollection();

            AddBasicServices(services);

            services.AddSingleton(typeof(ITransactionService), transactionServiceType);

            foreach (var configureServices in this.configureServicesDelegates)
            {
                configureServices(services);
            }

            // Build the container and configure the runtime client.
            var serviceProvider = services.BuildServiceProvider();

            // Create the host instance.
            var host = ActivatorUtilities.CreateInstance<TransactionManagerHost>(serviceProvider);

            this.built = true;

            return host;
        }

        private void AddBasicServices(ServiceCollection services)
        {
            //
            // Register configured and intrinsic types
            // 

            services.AddSingleton(transactionsConfiguration);
            services.AddSingleton<Factory<string, Logger>>(LogManager.GetLogger);

            //
            // Based on the transaction configuration process the type information
            //

            services.AddSingleton<TransactionLog>();

            ValidateTransactionTypeInterfaces(transactionsConfiguration.LogStorageType, typeof(ITransactionLogStorage));
            var transactionLogStorageType = transactionsConfiguration.LogStorageType ?? typeof(MemoryTransactionLogStorage);
            services.AddSingleton(typeof(ITransactionLogStorage), transactionLogStorageType);

            services.AddSingleton<ITransactionManager, TransactionManager>();
        }

        private static void ValidateTransactionTypeInterfaces(Type type, Type requiredInterfaceType)
        {
            if (type == null)
            {
                return;
            }

            if (type != null && !requiredInterfaceType.IsAssignableFrom(type))
            {
                throw new InvalidOperationException(string.Format("{0} is not a type of {1}.", type, requiredInterfaceType));
            }
        }
    }
}
