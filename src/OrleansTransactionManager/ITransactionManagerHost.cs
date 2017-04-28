using System.Threading;

namespace Orleans.Transactions
{
    /// <summary>
    /// The ITransactionManagerHost interface for external transaction manager hosts.
    /// </summary>
    public interface ITransactionManagerHost
    {
        /// <summary>
        /// This method starts the transaction manager host and when returns the transaction manager is fully stopped.
        /// </summary>
        /// <param name="cancellationToken">Stops the host when cancellation is requested for the specified token.</param>
        void Run(CancellationToken cancellationToken);
    }
}
