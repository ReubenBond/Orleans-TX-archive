using GeoBenchmarks.Operations;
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
    [Serializable]
    class Withdrawal : AccountOperation, IMixedOperation<AccountState, bool>
    {
        /// <summary>
        /// The amount which we want to withdraw
        /// </summary>
        public int Amount;

        public bool Execute(AccountState state)
        {   
            if (state.Balance >= Amount)
            {
                state.Balance -= Amount;
                return true;
            }
            else
            {
                // Even if the operation fails, perform a write.
                state.Balance -= 0;
                state.PreconditionFailed += 1;
                return false;
            }
        }
    }
}
