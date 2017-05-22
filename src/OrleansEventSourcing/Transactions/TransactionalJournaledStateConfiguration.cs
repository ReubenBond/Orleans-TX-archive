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

        public TransactionalJournaledStateConfiguration(string logConsistencyProviderName, string storageProviderName, string stateName)
        {
            this.LogConsistencyProviderName = logConsistencyProviderName;
            this.StorageProviderName = storageProviderName;
            this.StateName = stateName;
        }



        public string LogConsistencyProviderName { get; }
        public string StorageProviderName { get; }
        public string StateName { get; }
    }

    public interface IConfigurableTransactionalJournaledState
    {
        void Configure(TransactionalJournaledStateConfiguration config);
    }
}
