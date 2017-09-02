using GeoBenchmarks.Operations;
using System;
using Orleans.Concurrency;
using System.Collections.Generic;
using TPCC.Operations.Customer;

namespace TPCC.Operations.CustomerList
{
    /// <summary>
    /// A list of customers ordered by lastname and then by firstname.
    /// Used to retrieve a customer's ID when transactions are issued 
    /// using a customer's lastname.
    /// </summary>
    [Serializable, Immutable]
    public abstract class CustomerListOperation : IStorageOperation<SortedList<string, string>>
    {
        /// <summary>
        /// GrainId and Tpc-c addressable ID
        /// Should be of the form: WNN-DN-CL-XXX , 
        /// example: W00-D0-CL-BARBARABAR is customer list "BARBARABAR" from district 1 and warehouse1
        /// </summary>
        public string CustomerListId { get; set; }

        public string Key => CustomerListId;
    }


    /// <summary>
    /// A sorted list of (first name, customer id) pairs
    /// </summary>
    [Serializable]
    public class CustomerListState : List<KeyValuePair<string, string>> { }
}
