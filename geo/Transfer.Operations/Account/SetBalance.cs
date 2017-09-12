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
    /// Deposits money into an account.
    /// </summary>
    [Serializable, Immutable]
    public class SetBalance : AccountOperation, IUpdateValueOperation<AccountState>
    {
        /// <summary>
        /// The new balance
        /// </summary>
        public int NewBalance { get; set; }

        public void Execute(AccountState state, out AccountState newState)
        {
            newState = new AccountState() { Balance = NewBalance };
        }
    }
}