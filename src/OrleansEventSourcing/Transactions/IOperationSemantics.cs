
using Orleans.Facet;
using System;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{


    public interface IOperationSemantics<in TState, in TOperation>
    {
        /// <summary>
        /// Applies an operation to the state. Modifies the state object.
        /// </summary>
        void Apply(TState state, TOperation op);

        /// <summary>
        /// Applies an operation to the state and returns a value. 
        /// </summary>
        /// <typeparam name="TResult">The type of the return value</typeparam>
        TResult Apply<TResult>(TState state, TOperation op);

        /// <summary>
        /// Optionally, convey to the runtime that 
        /// two operations are independent, i.e. commutative, to enable optimizations. 
        /// The effects are undefined (possibly disastrous) if this returns true for non-commutative operations.
        /// </summary>
        bool AreIndependent(TOperation op1, TOperation op2);
    }


    public class DefaultOperationSemantics<TState, TOperation> : IOperationSemantics<TState, TOperation>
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
            return (TResult)s.Apply(e);
        }

        public bool AreIndependent(TOperation op1, TOperation op2)
        {
            return false;
        }
    }
}
