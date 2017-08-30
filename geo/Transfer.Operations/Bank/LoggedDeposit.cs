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

            var logOperation = new Log.Deposit()
            {
                AccountNumber = To,
                Amount = Amount
            };

            // Durably enqueue an operation to the log for later processing.
            await context.Perform(new QueueOperation()
            {
                QueueName = "log",
                Operation = logOperation
            });

            return Amount;
        }
    }
}