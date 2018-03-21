using Operations;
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
 
}
