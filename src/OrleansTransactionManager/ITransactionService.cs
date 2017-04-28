using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <summary>
    /// The ITransactionService provides a lifetime manageable abstraction for all external transaction manager services.
    /// </summary>
    public interface ITransactionService
    {
        /// <summary>
        /// Start is called by the host to initiate the beginning of operation.
        /// </summary>
        /// <returns></returns>
        Task Start();

        /// <summary>
        /// Stop is called by the host to initiate the graceful shutdown.
        /// </summary>
        /// <returns></returns>
        Task Stop();
    }
}
