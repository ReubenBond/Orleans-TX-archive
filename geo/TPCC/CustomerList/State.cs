using GeoBenchmarks.Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;
using TPCC.Operations.Customer;

namespace TPCC.Operations.CustomerList
{

    /// <summary>
    /// A list of customers with the same last name, for a given warehouse and district.
    /// Used to retrieve a customer's ID when transactions are issued 
    /// using a customer's lastname.
    /// </summary>
    [Serializable]
    public class CustomerListState : List<KeyValuePair<string, string>>
    {
    }

    /// <summary>
    /// Base class for all operations targeting customer lists.
    /// </summary>
    [Serializable, Immutable]
    public abstract class CustomerListOperation : IStorageOperation<CustomerListState>
    {
        /// <summary>
        /// Customer lists are keyed by an id that includes warehouse, district, and last name
        /// </summary>
        public string Key => CustomerListId;

        /// <summary>
        /// format WNN-DN-CL-XXX,
        /// example: W00-D0-CL-BARBARABAR is customer list for last name "BARBARABAR" from district 1 and warehouse1
        /// </summary>
        public string CustomerListId { get; set; }
    }


 
}
