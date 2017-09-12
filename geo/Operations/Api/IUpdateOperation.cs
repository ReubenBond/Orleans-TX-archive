using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations.Implementation;

namespace GeoBenchmarks.Operations
{
    public interface IUpdateOperation
    {

    }

    

    /// <summary>
    /// An operation that reads and updates a storage record.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    public interface IUpdateOperation<TState> : IUpdateOperation, IStorageOperation<TState> where TState : class
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        void Execute(TState state);
    }

    /// <summary>
    /// An operation that reads and updates a storage record, and returns a value.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    public interface IUpdateOperation<TState, out TResult> : IStorageOperation<TState> where TState : class
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        /// <returns>The return value for this operation.</returns>    
        TResult Execute(TState state);
    }

    /// <summary>
    /// An operation that reads and updates a storage record.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    public interface IUpdateValueOperation<TState> : IUpdateOperation, IStorageOperation<TState> where TState : struct
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        void Execute(TState state, out TState newState);
    }

    /// <summary>
    /// An operation that reads and updates a storage record, and returns a value.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    public interface IUpdateValueOperation<TState, out TResult> : IStorageOperation<TState> where TState : struct
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        /// <returns>The return value for this operation.</returns>    
        TResult Execute(TState state, out TState newState);
    }

}
