using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    internal class Context : IContext
    {
        public IGrainFactory GrainFactory;

        public bool IsClient;

        public Settings Settings;

        public Task<TReturn> Perform<TState, TReturn>(IReadOperation<TState, TReturn> operation)
        {
            var grain = ImplementationSelector.GetGrain<TState>(Settings.Implementation, GrainFactory, operation.Key);
            return grain.Read(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateOperation<TState> operation)
        {
            var grain = ImplementationSelector.GetGrain<TState>(Settings.Implementation, GrainFactory, operation.Key);
            return grain.Update(operation, Settings);
        }

        /// <inheritdoc/>
        public Task<TReturn> Perform<TState, TReturn>(IMixedOperation<TState, TReturn> operation)
        {
            var grain = ImplementationSelector.GetGrain<TState>(Settings.Implementation, GrainFactory, operation.Key);
            return grain.Mixed(operation, Settings);
        }

        public Task<TReturn> Perform<TReturn>(IComposedOperation<TReturn> operation)
        {
            var requiresTransaction = operation.IsTransactional && !Settings.AllTransactionsDisabled;

            if (!requiresTransaction && !IsClient)
            {
                // we can execute directly 
                return operation.Execute(this);
            }
            else
            {
                // we need to go through a stateless grain
                var coordinator = GrainFactory.GetGrain<ICoordinatorGrain>(0);

                if (requiresTransaction)
                {
                    return coordinator.Transactionally(operation, Settings);
                }
                else
                {
                    return coordinator.NonTransactionally(operation, Settings);
                }
            }
        }

        public async Task Enqueue(string name, IQueueableOperation operation)
        {
            // Durably enqueue an operation to the log for later processing.
            await Perform(new EnqueueOperation()
            {
                QueueName = name,
                Operation = operation
            });
        }
    }
}
