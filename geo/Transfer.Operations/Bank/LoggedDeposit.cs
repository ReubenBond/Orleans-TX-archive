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
    public class LoggedDeposit : IComposedOperation<int>
    {
        public Guid To { get; set; }

        public int Amount { get; set; }


        /// <summary>
        /// The desired transactional guarantees.
        /// </summary>
        public ExecutionMode RequiredMode { get; set; }

        public async Task<int> Execute(IContext context)
        {
            await context.Perform(new Account.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            });

            var logOperation = new Log.DepositRecord()
            {
                AccountNumber = To,
                Amount = Amount
            };

            await context.Enqueue("log", logOperation);

            return Amount;
        }
    }
}