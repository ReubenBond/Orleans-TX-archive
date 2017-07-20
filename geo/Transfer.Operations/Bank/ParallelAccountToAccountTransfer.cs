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
    public class ParallelAccountToAccountTransfer : IComposedOperation<Tuple<bool, int>>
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

        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            List<Task> TaskList = new List<Task>();

            var abortingWithdrawl = context.Perform(new Account.AbortingWithdrawal()
            {
                AccountNumber = From,
                Amount = Amount
            });

            // Perform in parallel.
            TaskList.Add(abortingWithdrawl);

            TaskList.Add(context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            }));

            Task.WaitAll(TaskList.ToArray());

            // Return result of withdrawl and balance after withdrawl.
            return await abortingWithdrawl;
        }
    }
}
