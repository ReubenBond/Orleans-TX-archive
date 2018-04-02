using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public interface IContext
    { 
        /// <summary>
        /// Perform a <see cref="IReadOperation{TState,TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TState, TResult>(IReadOperation<TState, TResult> operation) where TState : class, new();

        /// <summary>
        /// Perform a <see cref="IUpdateOperation{TState}"/>.
        /// </summary>
        Task Perform<TState>(IUpdateOperation<TState> operation) where TState : class, new();

        /// <summary>
        /// Perform a <see cref="IUpdateOperation{TState,TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TState, TResult>(IUpdateOperation<TState, TResult> operation) where TState : class, new();

        /// <summary>
        /// Perform a <see cref="IReadValueOperation{TState,TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TState, TResult>(IReadValueOperation<TState, TResult> operation) where TState : struct;

        /// <summary>
        /// Perform a <see cref="IUpdateValueOperation{TState}"/>.
        /// </summary>
        Task Perform<TState>(IUpdateValueOperation<TState> operation) where TState : struct;

        /// <summary>
        /// Perform a <see cref="IUpdateValueOperation{TState,TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TState, TResult>(IUpdateValueOperation<TState, TResult> operation) where TState : struct;

        /// <summary>
        /// Perform a <see cref="IComposedOperation{TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TResult>(IComposedOperation<TResult> operation);

        /// <summary>
        /// Perform a <see cref="NoOperation"/>.
        /// </summary>
        Task Perform(NoOperation operation);

        /// <summary>
        /// Perform a <see cref="ConstantOperation{TResult}"/>.
        /// </summary>
        Task<TResult> Perform<TResult>(ConstantOperation<TResult> operation);

        /// <summary>
        /// Transactionally queue an operation for later execution.
        /// </summary>
        /// <param name="queueName">the name of the queue</param>
        /// <param name="operation">the operation that should be queued</param>
        /// <returns></returns>
        Task Enqueue(string queueName, IOperation operation);

        void ResetCounters();

        void GetCounters(out int storageOperationsCount, out int composedOperationsCount);
       

        #region settings

        /// <summary>
        /// If non-null, trace operations made by this client
        /// </summary>
        string TraceContext { get; set; }

        /// <summary>
        /// A bucketer defines how to assign keys to buckets
        /// </summary>
        IPartitionOracle PartitionOracle { get; set; }


        ITracer Tracer { get; }

        #endregion
    }
}