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
    public class Withdrawal : AccountOperation, IMixedOperation<AccountState, Tuple<bool, int>>
    {
        /// <summary>
        /// The amount which we want to withdraw
        /// </summary>
        public int Amount { get; set; }

        public Tuple<bool, int> Execute(AccountState state)
        {   
            if (state.Balance >= Amount)
            {
                state.Balance -= Amount;
                return new Tuple<bool, int>(true, state.Balance);
            }
            else
            {
                // Even if the operation fails, perform a write.
                state.Balance -= 0;
                state.PreconditionFailed += 1;
                return new Tuple<bool, int>(false, state.Balance);
            }
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
