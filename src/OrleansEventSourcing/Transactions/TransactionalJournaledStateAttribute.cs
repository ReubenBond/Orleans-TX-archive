using Microsoft.Extensions.DependencyInjection;
using Orleans.Facet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    public class TransactionalJournaledStateAttribute : FacetAttribute
    {
        public string LogConsistencyProviderName { get; set; }
        public string StorageProviderName { get; set; }
        public string StateName { get; }

        public override Factory<object> GetFactory(IServiceProvider serviceProvider, Type parameterType, string parameterName)
        {
            var config = new TransactionalJournaledStateConfiguration(LogConsistencyProviderName, StorageProviderName, StateName ?? parameterName);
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
