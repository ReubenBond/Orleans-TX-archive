using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Specialized;

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// The lists of customers only support creation, done on init.
    /// During the benchmark, customers are never created.
    /// </summary>
    [Serializable, Immutable]
    public class CustomerListCreation : CustomerListOperation, IUpdateOperation<CustomerListState>
    {
        public CustomerList CustomerList { get; set; }

        public void Execute(CustomerListState state)
        {
            state.CustomerList = CustomerList;
        }
    }
}