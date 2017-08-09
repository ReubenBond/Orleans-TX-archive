using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Runtime.Configuration;

namespace Orleans.Transactions.Tests
{
    public class TransactionsStartup
    {
        public virtual IServiceProvider ConfigureServices(IServiceCollection services)
        {
            // register services needed by transactional journaling
            services.UseTransactionalJournaling();
            // register services used for test senarios
            services.AddTransient(typeof(IDeactivatingTransactionState<>), typeof(DeactivatingTransactionState<>));
            // build container
            return services.BuildServiceProvider();
        }
    }
}
