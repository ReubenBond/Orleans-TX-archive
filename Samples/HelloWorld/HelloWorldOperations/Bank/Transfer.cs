using Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelloWorldOperations
{
    /// <summary>
    /// Atomically transfers money between two accounts.
    /// </summary>
    [Serializable]
    public class Transfer : IComposedOperation<bool>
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
            var gotmoney = await context.Perform(new Withdrawal()
                {
                    AccountNumber = From,
                    Amount = Amount
                });

            if (gotmoney)
            {
                await  context.Perform(new Deposit()
                    {
                        AccountNumber = To,
                        Amount = Amount
                    });
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}
