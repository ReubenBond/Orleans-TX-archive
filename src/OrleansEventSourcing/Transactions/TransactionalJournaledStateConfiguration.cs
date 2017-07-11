using Orleans.Facet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    public class TransactionalJournaledStateConfiguration
    {
        public TransactionalJournaledStateConfiguration(FacetConfiguration facetConfig)
        {
            this.StateName = facetConfig.ParameterName;
        }

        public TransactionalJournaledStateConfiguration(string logConsistencyProviderName, string storageName, string stateName)
        {
            this.LogConsistencyProviderName = logConsistencyProviderName;
            this.StorageName = storageName;
            this.StateName = stateName;
        }



        public string LogConsistencyProviderName { get; }
        public string StorageName { get; }
        public string StateName { get; }
    }

    public interface IConfigurableTransactionalJournaledState
    {
        void Configure(TransactionalJournaledStateConfiguration config);
    }
}
