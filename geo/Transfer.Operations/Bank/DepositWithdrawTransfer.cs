using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Bank
{
    [Serializable]
    public class DepositWithdrawTransfer : IComposedOperation<Tuple<bool, int>>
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
        public bool IsTransactional => false;

        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            int rand = new Random().Next(1, 100);

            if (rand > 90)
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
            }
            else if (rand % 2 == 0)
            {
                await context.Perform(new Account.AbortingWithdrawal()
                {
                    AccountNumber = To,
                    Amount = Amount
                });
            }
            else
            {
                await context.Perform(new Account.Deposit()
                {
                    AccountNumber = From,
                    Amount = Amount
                });
            }

            return new Tuple<bool, int>(true, 0);
        }
    }
}