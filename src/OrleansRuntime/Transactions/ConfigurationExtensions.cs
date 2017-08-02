using Microsoft.Extensions.DependencyInjection;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Runtime.Transactions
{

    /// <summary>
    /// Extension methods for configuration classes specific to OrleansEventSourcing.dll 
    /// </summary>
    public static class TransactionRuntimeConfigurationExtensions
    {
        // configure this runtime to use a single global TM
        public static void UseSingleTM(this IServiceCollection services)
        {
            services.AddSingleton<ITransactionAgent, TransactionAgent>();
        }

        // configure this runtime to use one TM per grain
        public static void UsePerGrainTM(this IServiceCollection services)
        {
            services.AddSingleton<ITransactionAgent, TransactionAgent2>();
        }
    }

}
