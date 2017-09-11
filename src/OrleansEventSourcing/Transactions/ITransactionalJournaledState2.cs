
using Orleans.Facet;
using System;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// </summary>
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TEvent">A common base class for the events</typeparam>
    public interface ITransactionalJournaledState2<TState,TEvent> : IGrainFacet
        where TState : class, new()
    {
        /// <summary>
        /// Performs a read operation and returns the result.
        /// </summary>
        /// <param name="event">The event to raise</param>
        Task<TResult> PerformReadOperation<TResult>(
            Func<TState,TResult> apply
            );


        /// <summary>
        /// Performs an update operation and returns the result.
        /// </summary>
        Task<TResult> PerformMixedOperation<TOperation, TResult>(
            TOperation operation,
            Func<TState, TOperation, TResult> apply
            )
            where TOperation : TEvent;

        /// <summary>
        /// Performs an update operation and returns the result.
        /// </summary>
        Task PerformUpdateOperation(
            TEvent operation
            );


        Action<TState, TEvent> ApplicationFunction { get; set; }
    }


}
