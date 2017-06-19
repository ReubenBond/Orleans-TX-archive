using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Extension methods for configuring services implemented by OrleansEventSourcing.dll 
    /// </summary>
    public static class ServiceConfigurationExtensions
    {
        /// <summary>
        /// Adds support for <see cref="ITransactionalJournaledState{S,E}"/> facets."/>
        /// </summary>
        /// <param name="config">The cluster configuration object to add provider to.</param>
        /// <param name="providerName">The provider name.</param>
        public static void AddTransactionalJournaledState(
            this IServiceCollection services)
        {
            services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));
        }

     
    }
}
