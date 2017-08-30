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
    public class ParallelTransfer : IComposedOperation<int>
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
        /// The desired transactional guarantees.
        /// </summary>
        public ExecutionMode RequiredMode { get; set; }

        public async Task<int> Execute(IContext context)
        {
            // perform both tasks in parallel, optimistically
            // if the withdrawal fails, it throws an exception which rolls everything back

            var withdrawTask = context.Perform(new Account.Withdrawal()
            {
                AccountNumber = From,
                Amount = Amount
            });

            var depositTask = context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });

            await depositTask;
            await withdrawTask;

            return withdrawTask.Result;
        }
    }
}
