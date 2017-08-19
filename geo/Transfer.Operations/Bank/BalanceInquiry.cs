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
    public class BalanceInquiry : IComposedOperation<Tuple<bool, int>>
    {
        /// <summary>
        /// The account to credit.
        /// </summary>
        public Guid AccountNumber { get; set; }
     
        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional { get; set; }


        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            var Amount = await context.Perform(new Account.BalanceInquiry()
            {
                AccountNumber = AccountNumber,
            });

            return new Tuple<bool, int>(true, Amount);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}
