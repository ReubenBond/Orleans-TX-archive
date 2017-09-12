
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
        /// Defines how to apply operations to a given state.  
        /// </summary>
        IOperationApplicator<TState,TOperation> OperationApplicator { get; set; }
    }
     

    public interface IOperationApplicator<in TState, in TOperation>
    {
        /// <summary>
        /// Applies an operation to the state. Modifies the state object.
        /// </summary>
        void Apply(TState state, TOperation @event);

        /// <summary>
        /// Applies an operation to the state and returns a value. 
        /// </summary>
        /// <typeparam name="TResult">The type of the return value</typeparam>
        TResult Apply<TResult>(TState state, TOperation @event);
    }


    public class DefaultOperationApplicator<TState,TOperation> : IOperationApplicator<TState,TOperation>
    {
        public void Apply(TState state, TOperation @event)
        {
            dynamic s = state;
            dynamic e = @event;
            s.Apply(e);
        }

        public TResult Apply<TResult>(TState state, TOperation @event)
        {
            dynamic s = state;
            dynamic e = @event;
            return (TResult) s.Apply(e);
        }

    }
}
