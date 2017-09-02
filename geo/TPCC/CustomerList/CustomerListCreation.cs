using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;

namespace TPCC.Operations.CustomerList
{
    /// <summary>
    /// The lists of customers only support creation, done on init.
    /// During the benchmark, customers are never created.
    /// </summary>
    [Serializable, Immutable]
    public class CustomerListCreation : CustomerListOperation, IUpdateOperation<CustomerListState>
    {
        public List<KeyValuePair<string, string>> InitialEntries { get; set; }

        public void Execute(CustomerListState state)
        {
            foreach (var kvp in InitialEntries)
                state.Add(kvp);
        }
    }
}