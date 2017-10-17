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
    /// Tries to withdraw money from an account. Returns false if the balance is insufficient.
    /// </summary>
    [Serializable, Immutable]
    public class Withdrawal : AccountOperation, IUpdateValueOperation<AccountState, int>
    {
        /// <summary>
        /// The amount which we want to withdraw
        /// </summary>
        public int Amount { get; set; }

        public int Execute(AccountState state, out AccountState newState)
        {   
            if (state.Balance >= Amount)
            {
                newState = new AccountState() { Balance = state.Balance - Amount };
                return newState.Balance;
            }
            else
            {
                throw new InsufficientFundsException(state.Balance, Amount);
            }
        }
    }
}
