using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Bank
{
    /// <summary>
    /// Deposits money into a single account.
    /// </summary>
    [Serializable, Immutable]
    public class Deposit : IComposedOperation<Tuple<bool, int>>
    {
        /// <summary>
        /// The account to credit.
        /// </summary>
        public Guid To { get; set; }

        /// <summary>
        /// The amount to transfer.
        /// </summary>
        public int Amount { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional { get; set; }

        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            var successful = await context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });

            return successful;
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
