using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal class Context : IContext
    {
        public IGrainFactory GrainFactory;

        public bool IsClient;

        public Settings Settings;

        public Task<TReturn> Perform<TState,TReturn>(IReadOperation<TState, TReturn> operation)
        {
            if (!Settings.AllTransactionsDisabled)
            {
                return (GrainFactory.GetGrain<IGenericTxStorageGrain<TState>>(operation.Key)).Read<TReturn>(operation, Settings);
            }
            else
            {
                return (GrainFactory.GetGrain<IGenericStorageGrain<TState>>(operation.Key)).Read(operation, Settings);
            }
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateOperation<TState> operation)
        {
            if (!Settings.AllTransactionsDisabled)
            {
                return (GrainFactory.GetGrain<IGenericTxStorageGrain<TState>>(operation.Key)).Update(operation, Settings);
            }
            else
            {
                return (GrainFactory.GetGrain<IGenericStorageGrain<TState>>(operation.Key)).Update(operation, Settings);
            }
        }

        /// <inheritdoc/>
        public Task<TReturn> Perform<TState, TReturn>(IMixedOperation<TState, TReturn> operation)
        {
            if (!Settings.AllTransactionsDisabled)
            {
                return (GrainFactory.GetGrain<IGenericTxStorageGrain<TState>>(operation.Key)).Mixed(operation, Settings);
            }
            else
            {
                return (GrainFactory.GetGrain<IGenericStorageGrain<TState>>(operation.Key)).Mixed(operation, Settings);
            }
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
                var coordinator = GrainFactory.GetGrain<IGenericCoordinatorGrain>(0);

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
 
    }
}
