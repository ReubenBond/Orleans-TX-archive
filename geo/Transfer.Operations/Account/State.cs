using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Account
{
    /// <summary>
    /// The information stored for each account
    /// </summary>
    [Serializable]
    public struct AccountState
    {
        /// <summary>
        /// The current balance in the account
        /// </summary>
        public int Balance { get; set; }
    }   
    

    /// <summary>
    /// Base class for all operations targeting accounts.
    /// </summary>
    [Serializable, Immutable]
    public abstract class AccountOperation : IStorageOperation<AccountState>
    {
        /// <summary>
        /// Accounts are keyed by the account number
        /// </summary>
        public string Key => AccountNumber.ToString();


        /// <summary>
        /// The target account 
        /// </summary>
        public Guid AccountNumber { get; set; }
    }


}
