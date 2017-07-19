using GeoBenchmarks.Operations;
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
    [Serializable]
    public class Deposit : IComposedOperation<bool>
    {
        /// <summary>
        /// The account to credit.
        /// </summary>
        public Guid To;

        /// <summary>
        /// The amount to transfer.
        /// </summary>
        public int Amount;

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
            await context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });
            return true;
        }
    }
}
