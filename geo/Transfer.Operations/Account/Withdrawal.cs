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
    public class Withdrawal : AccountOperation, IMixedOperation<AccountState, int>
    {
        /// <summary>
        /// The amount which we want to withdraw
        /// </summary>
        public int Amount { get; set; }

        public int Execute(AccountState state)
        {   
            if (state.Balance >= Amount)
            {
                state.Balance -= Amount;

                // returns the remaining balance
                return state.Balance;
            }
            else
            {
                throw new InsufficientFundsException(state.Balance, Amount);
            }
        }
    }
}
