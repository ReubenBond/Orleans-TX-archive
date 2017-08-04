using System;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Facet;

namespace Orleans.EventSourcing.Transactions
{
    public class TransactionalJournaledStateAttribute : FacetAttribute
    {
        public string LogConsistencyProviderName { get; set; }
        public string StorageName { get; set; }
        public string StateName { get; set; }

        public override Factory<object> GetFactory(IServiceProvider serviceProvider, Type parameterType, string parameterName)
        {
            var config = new TransactionalJournaledStateConfiguration(LogConsistencyProviderName, StorageName, StateName ?? parameterName);
            return () =>
            {
                object facet = serviceProvider.GetRequiredService(parameterType);
                IConfigurableTransactionalJournaledState configurable = facet as IConfigurableTransactionalJournaledState;
                configurable?.Configure(config);
                return facet;
            };
        }
    }
}
