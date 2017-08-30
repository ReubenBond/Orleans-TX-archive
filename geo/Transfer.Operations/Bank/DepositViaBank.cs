using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations;
using Orleans.Concurrency;

namespace Transfer.Operations.Bank
{    
    [Serializable, Immutable]
    public class DepositViaBank : IComposedOperation<int>
    {
        /// <summary>
        /// The target account 
        /// </summary>
        public Guid AccountNumber { get; set; }

        /// <summary>
        /// The amount which we want to deposit
        /// </summary>
        public int Amount { get; set; }

        /// <summary>
        /// The desired transactional guarantees.
        /// </summary>
        public ExecutionMode RequiredMode { get; set; }

        public async Task<int> Execute(IContext context)
        {
            await context.Perform(new Account.Deposit()
            {
                AccountNumber = AccountNumber,
                Amount = Amount
            });
            return Amount;
        }

    }
}
