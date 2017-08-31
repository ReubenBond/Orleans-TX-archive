using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Specialized;
using System.Collections.Generic;

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// The lists of customers only support creation, done on init.
    /// During the benchmark, customers are never created.
    /// </summary>
    [Serializable, Immutable]
    public class GetCustomerIdFromLastName : CustomerListOperation, IReadOperation<CustomerListState, string>
    {
        public string LastName { get; set; }

        public string Execute(CustomerListState state)
        {
            foreach (KeyValuePair<string, string> kv in state.CustomerList[LastName])
            {
                return kv.Value;
            }
            throw new KeyNotFoundException();
        }
    }
}