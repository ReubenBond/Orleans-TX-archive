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
        public bool IsTransactional { get; set; }

        public async Task<Tuple<bool, int>> Execute(IContext context)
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
            await context.Perform(new EnqueueOperation()
            {
                QueueName = "log",
                Operation = logOperation
            });

            return new Tuple<bool, int>(true, Amount);
        }

        public async Task Invoke(IContext context)
        {
            await context.Perform(this);
        }
    }
}