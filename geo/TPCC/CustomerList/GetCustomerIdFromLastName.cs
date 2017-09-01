using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Specialized;
using System.Collections.Generic;

namespace TPCC.Operations.CustomerList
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
            if (state.Count == 0)
            {
                return null;
            }
            else
            {
                return state[((state.Count + 1) / 2) - 1].Value;
            }
        }
    }
}