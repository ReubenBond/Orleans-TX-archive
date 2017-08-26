using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IContext
    { 
        /// <summary>
        /// Perform a <see cref="IReadOperation{TState,TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TState, TReturn>(IReadOperation<TState, TReturn> operation);

        /// <summary>
        /// Perform a <see cref="IUpdateOperation{TState}"/>.
        /// </summary>
        Task Perform<TState>(IUpdateOperation<TState> operation);

        /// <summary>
        /// Perform a <see cref="IMixedOperation{TState,TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TState, TReturn>(IMixedOperation<TState, TReturn> operation);

        /// <summary>
        /// Perform a <see cref="IComposedOperation{TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TReturn>(IComposedOperation<TReturn> operation);

        /// <summary>
        /// Transactionally queue an operation for later execution.
        /// </summary>
        /// <param name="name">the name of the queue</param>
        /// <param name="operation">the operation that should be queued</param>
        /// <returns></returns>
        Task Enqueue(string name, IQueueableOperation operation);
    }
}