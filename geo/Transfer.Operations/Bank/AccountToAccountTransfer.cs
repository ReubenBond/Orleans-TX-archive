using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Bank
{
    /// <summary>
    /// Atomically transfers money between two accounts.
    /// </summary>
    [Serializable]
    public class AccountToAccountTransfer : IComposedOperation<bool>
    {
        /// <summary>
        /// The account to debit.
        /// </summary>
        public Guid From;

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
            var successful = await context.Perform(new Account.Withdrawal()
            {
                AccountNumber = From,
                Amount = Amount
            });

            if (successful.Item1)
            {
                await context.Perform(new Account.Deposit()
                {
                    AccountNumber = To,
                    Amount = Amount
                });
                return true;
            }
            else
            {
                // Always log a write operation for the deposit, 
                // regardless of the withdrawl was successful.
                await context.Perform(new Account.Deposit()
                {
                    AccountNumber = To,
                    Amount = 0
                });

                // Precondition failed.
                return false;
            }
        }
    }
}
