using System;
using Orleans.Runtime.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;

namespace Orleans.Transactions
{
    /// <summary>
    /// <see cref="ITransactionManagerHostBuilder"/> extension methods.
    /// </summary>
    public static class TransactionManagerHostBuilderExtensions
    {
        /// <summary>
        /// Provide a simple way to configure the host to use the Orleans Client based implementation of the <see cref="ITransactionService"/>.
        /// </summary>
        /// <param name="builder"><see cref="ITransactionManagerHostBuilder"/> instance the extension method was invoked on.</param>
        /// <param name="configureAction">Action to change the Orleans Client configuration programatically.</param>
        /// <returns>The builder itself for fluent API support.</returns>
        public static ITransactionManagerHostBuilder UseOrleansClientTransactionService(this ITransactionManagerHostBuilder builder, Action<ClientConfiguration> configureAction = null)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            //
            // Create default client configuration object and invoke the configuration action if specified.
            //

            var clientConfiguration = ClientConfiguration.LocalhostSilo();

            configureAction?.Invoke(clientConfiguration);

            SetupOrleansClient(builder, clientConfiguration);

            return builder;
        }

        /// <summary>
        /// Provide a simple way to configure the host to use the Orleans Client based implementation of the <see cref="ITransactionService"/>.
        /// </summary>
        /// <param name="builder"><see cref="ITransactionManagerHostBuilder"/> instance the extension method was invoked on.</param>
        /// <param name="clientConfiguration">Orleans Client configuration object to use.</param>
        /// <returns>The builder itself for fluent API support.</returns>
        public static ITransactionManagerHostBuilder UseOrleansClientTransactionService(this ITransactionManagerHostBuilder builder, ClientConfiguration clientConfiguration)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            if (clientConfiguration == null)
            {
                throw new ArgumentNullException(nameof(clientConfiguration));
            }

            SetupOrleansClient(builder, clientConfiguration);

            return builder;
        }

        /// <summary>
        /// Provide a simple way to configure the host to use the Orleans Client based implementation of the <see cref="ITransactionService"/>.
        /// </summary>
        /// <param name="builder"><see cref="ITransactionManagerHostBuilder"/> instance the extension method was invoked on.</param>
        /// <param name="orleansClient">Already setup Orleans Client instance.</param>
        /// <returns>The builder itself for fluent API support.</returns>
        public static ITransactionManagerHostBuilder UseOrleansClientTransactionService(this ITransactionManagerHostBuilder builder, IClusterClient orleansClient)
        {
            if (builder == null)
            {
                throw new ArgumentNullException(nameof(builder));
            }

            if (orleansClient == null)
            {
                throw new ArgumentNullException(nameof(orleansClient));
            }

            builder.UseTransactionService<OrleansClientTransactionService>()
                .ConfigureServices(services =>
                {
                    services.AddSingleton(orleansClient);

                    services.AddSingleton(sp => orleansClient.ServiceProvider.GetRequiredService<SerializationManager>());
                });

            return builder;
        }

        private static void SetupOrleansClient(ITransactionManagerHostBuilder builder, ClientConfiguration clientConfiguration)
        {
            //
            // Register Orleans Client specific external TransactionManager specific implementations.
            //

            var orleansClient = new ClientBuilder()
                .UseConfiguration(clientConfiguration)
                .Build();

            builder.UseOrleansClientTransactionService(orleansClient);
        }
    }
}
