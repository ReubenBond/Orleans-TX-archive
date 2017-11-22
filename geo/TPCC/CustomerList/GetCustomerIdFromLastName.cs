using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Specialized;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace TPCC.Operations.CustomerList
{

    [Serializable, Immutable]
    public class NoSuchCustomerException : Exception
    {
        public NoSuchCustomerException() : base() { }

        public override string Message => "Could not find a customer with this last name.";

#if !NETSTANDARD
        public NoSuchCustomerException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }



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
                throw new NoSuchCustomerException();
            }
            else if (state.Count == 1)
            {
                return state[0].Value;
            }
            else
            {
                return state[(state.Count + 1) / 2].Value;
            }
        }
    }
}