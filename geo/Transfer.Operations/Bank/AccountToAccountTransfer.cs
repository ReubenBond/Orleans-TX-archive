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
    /// Atomically transfers money between two accounts.
    /// </summary>
    [Serializable, Immutable]
    public class AccountToAccountTransfer : IComposedOperation<Tuple<bool, int>>
    {
        /// <summary>
        /// The account to debit.
        /// </summary>
        public Guid From { get; set; }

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

                return new Tuple<bool, int>(true, successful.Item2);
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
                return new Tuple<bool, int>(false, successful.Item2);
            }
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
