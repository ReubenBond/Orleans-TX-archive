using System;
using Microsoft.Extensions.DependencyInjection;

namespace Orleans.Transactions
{
    /// <summary>
    /// The ITransactionManagerHostBuilder defines the builder interface to build up an external transaction manager host
    /// with various configuration options.
    /// </summary>
    public interface ITransactionManagerHostBuilder
    {
        /// <summary>
        /// Adds the given configuration object to the builder.
        /// </summary>
        /// <param name="configuration">This configuration will be used to setup the <see cref="ITransactionManager" /> instance.</param>
        /// <returns>The builder itself for fluent API support.</returns>
        ITransactionManagerHostBuilder UseConfiguration(TransactionsConfiguration configuration);

        /// <summary>
        /// This method provides a way to add dependencies to the transaction manager host's dependency injection container.
        /// </summary>
        /// <param name="configureServices">Service collection to populate.</param>
        /// <returns>The builder itself for fluent API support.</returns>
        ITransactionManagerHostBuilder ConfigureServices(Action<IServiceCollection> configureServices);

        /// <summary>
        /// This method provides a way to define which <see cref="ITransactionService"/> should be run by the host.
        /// </summary>
        /// <typeparam name="T">Type of the <see cref="ITransactionService"/> to use.</typeparam>
        /// <returns>The builder itself for fluent API support.</returns>
        ITransactionManagerHostBuilder UseTransactionService<T>() where T : ITransactionService;

        /// <summary>
        /// This methods builds up the host object.
        /// </summary>
        /// <returns><see cref="ITransactionManagerHost"/> instance.</returns>
        ITransactionManagerHost Build();
    }
}
