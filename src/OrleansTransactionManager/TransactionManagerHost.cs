using System.Threading;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <inheritdoc />
    public class TransactionManagerHost : ITransactionManagerHost
    {
        private readonly ITransactionService transactionService;

        /// <summary>
        /// Default constructor.
        /// </summary>
        /// <param name="transactionService"><see cref="ITransactionService"/> instance.</param>
        public TransactionManagerHost(ITransactionService transactionService)
        {
            this.transactionService = transactionService;
        }

        /// <inheritdoc />
        public void Run(CancellationToken cancellationToken)
        {
            RunAsync(cancellationToken).GetAwaiter().GetResult();
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            await transactionService.Start().ConfigureAwait(false);

            var tcs = new TaskCompletionSource<bool>();

            cancellationToken.Register(s => ((TaskCompletionSource<bool>)s).SetResult(true), tcs);

            await tcs.Task.ConfigureAwait(false);

            await transactionService.Stop().ConfigureAwait(false);
        }
    }
}
