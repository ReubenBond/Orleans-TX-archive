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
    public class Deposit : AccountOperation, IMixedOperation<AccountState, Tuple<bool, int>>
    {
        /// <summary>
        /// The amount which we want to deposit
        /// </summary>
        public int Amount { get; set; }

        public Tuple<bool, int> Execute(AccountState state)
        {
            state.Balance += Amount;
            return new Tuple<bool, int>(true, state.Balance);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}