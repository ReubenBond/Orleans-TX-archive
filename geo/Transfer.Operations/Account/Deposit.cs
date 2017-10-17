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
    public class Deposit : AccountOperation, IUpdateValueOperation<AccountState,int>
    {
        /// <summary>
        /// The amount which we want to deposit
        /// </summary>
        public int Amount { get; set; }

        public int Execute(AccountState state, out AccountState newState)
        {
            newState = new AccountState() { Balance = state.Balance + Amount };
            return newState.Balance;
        }
    }
}