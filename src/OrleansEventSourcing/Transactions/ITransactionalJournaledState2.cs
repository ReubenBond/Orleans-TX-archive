
using Orleans.Facet;
using System;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with operation-based interface
    /// that respects Orleans transaction semantics
    /// </summary>
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TOperation">A common base class for the operations performed on the state</typeparam>
    public interface ITransactionalJournaledState2<TState,TOperation> : IGrainFacet
        where TState : class, new()
    {
        /// <summary>
        /// Performs a read operation and returns the result.
        /// </summary>
        /// <typeparam name="TResult">The type of the return value</typeparam>
        /// <param name="operation">The read operation to perform</param>
        Task<TResult> PerformRead<TResult>(TOperation operation);

        /// <summary>
        /// Performs an update operation, without returning any result.
        /// </summary>
        /// <param name="operation">The update operation to perform</param>
        Task PerformUpdate(TOperation operation);

        /// <summary>
        /// Performs an update operation and returns the result.
        /// </summary>
        /// <typeparam name="TResult">The type of the return value</typeparam>
        /// <param name="operation">The update operation to perform</param>
        Task<TResult> PerformUpdate<TResult>(TOperation operation);

        /// <summary>
        /// Defines how to apply operations to a given state, and may
        /// indicate independence of operations to improve performance.
        /// </summary>
        IOperationSemantics<TState,TOperation> OperationSemantics { get; set; }

        string logIdentity { get; set; }


        /// <summary>
        /// An identifier of the current transaction. Can be used for tracing and debugging.
        /// </summary>
        string CurrentTransactionId { get; }
    }
     
}
