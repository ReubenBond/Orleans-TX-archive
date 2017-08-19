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
    public class ParallelAccountToAccountTransfer : IComposedOperation<Tuple<bool, int>>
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
        public bool IsTransactional => true;

        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            var withdrawTask = context.Perform(new Account.AbortingWithdrawal()
            {
                AccountNumber = From,
                Amount = Amount
            });

            var depositTask = context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });

            var withdrawalResult = await withdrawTask;
            await depositTask;

            return new Tuple<bool, int>(true, withdrawalResult.Item2);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
