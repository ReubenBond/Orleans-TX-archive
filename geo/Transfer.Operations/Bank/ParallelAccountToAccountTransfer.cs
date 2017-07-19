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
    public class ParallelAccountToAccountTransfer : IComposedOperation<bool>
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
            List<Task> TaskList = new List<Task>();

            TaskList.Add(context.Perform(new Account.AbortingWithdrawal()
            {
                AccountNumber = From,
                Amount = Amount
            }));

            TaskList.Add(context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            }));

            Task.WaitAll(TaskList.ToArray());

            return true;
        }
    }
}
