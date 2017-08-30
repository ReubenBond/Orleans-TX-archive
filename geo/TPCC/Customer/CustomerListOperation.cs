using GeoBenchmarks.Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;

namespace TPCC.Operations.Customer
{
    /// <summary>
    /// A list of customers ordered by lastname and then by firstname.
    /// Used to retrieve a customer's ID when transactions are issued 
    /// using a customer's lastname.
    /// </summary>
    [Serializable, Immutable]
    public abstract class CustomerListOperation : IStorageOperation<CustomerState>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-CL-XXX (10 customer lists per district), 
        /// example: W00-D0-CL-VAR is customer list "VAR" from district 1 and warehouse1
        /// where all lastnames starting with "VAR" will be stored
        /// </summary>
        public string CustomerListId { get; set; }

        public string Key => CustomerListId;
    }

    [Serializable]
    public class CustomerList : SortedDictionary<string, SortedDictionary<string, string>> { }

    [Serializable]
    public class CustomerListState
    {
        public CustomerList CustomerList { get; set; } 
    }
}
