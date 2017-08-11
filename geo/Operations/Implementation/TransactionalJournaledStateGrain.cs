using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Serialization;
using Orleans.Concurrency;

namespace GeoBenchmarks.Operations.Implementation
{
    [Reentrant]
    public class TransactionalJournaledStateGrain<TState> : Grain, ITransactionalJournaledStateGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<TState, IUpdateOperation<TState>> store;

        //constructor method
        public TransactionalJournaledStateGrain(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState<TState, IUpdateOperation<TState>> store,
            SerializationManager sm
            )
        {
            this.store = store;
            store.ApplicationFunction = (state, update) =>
            {
                update.Execute(state);
            };
            this.sm = sm;
        }

        private SerializationManager sm;

        public Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            return Task.FromResult(op.Execute(store.State));
        }

        public Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            // TODO improve api to avoid this extra copy

            var state = store.State;

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            store.RaiseEvent(new MixedOperationWrapper<TState, TReturn> { Operation = op });

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            store.RaiseEvent(op);

            return Task.CompletedTask;
        }
    }
}