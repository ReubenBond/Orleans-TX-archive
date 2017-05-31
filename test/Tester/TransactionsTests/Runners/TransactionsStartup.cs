using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.EventSourcing.Transactions;

namespace Tester.TransactionsTests.Runners
{
    public class TransactionsStartup
    {
        public IServiceProvider ConfigureServices(IServiceCollection services)
        {
            services.AddTransient(typeof(ITransactionalJournaledState<,>), typeof(TransactionalJournaledState<,>));
            services.AddTransient(typeof(IDeactivatingTransactionState<>), typeof(DeactivatingTransactionState<>));
            return services.BuildServiceProvider();
        }
    }
}
