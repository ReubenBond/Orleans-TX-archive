using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Bank
{
    [Serializable, Immutable]
    public class LoggedDeposit : IComposedOperation<Tuple<bool, int>>
    {
        public Guid To { get; set; }

        public int Amount { get; set; }

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<Tuple<bool, int>> Execute(IContext context)
        {
            await context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });


            await context.Perform(new Log.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });

           return new Tuple<bool, int>(true, 0);
        }
    }
}