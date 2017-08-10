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
    /// Base class for all operations targeting accounts.
    /// </summary>
    [Serializable, Immutable]
    public abstract class AccountOperation : IStorageOperation<AccountState>
    {
        /// <summary>
        /// The target account 
        /// </summary>
        public Guid AccountNumber { get; set; }

        public string Key => AccountNumber.ToString();
    }


    [Serializable]
    public class AccountState
    {
        /// <summary>
        /// The current balance in the account
        /// </summary>
        public int Balance { get; set; }

        public int PreconditionFailed { get; set; } = 0;
    }
}
