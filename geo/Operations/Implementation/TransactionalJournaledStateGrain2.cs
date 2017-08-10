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
    public class TransactionalJournaledStateGrain2<TState> : Grain, ITransactionalJournaledStateGrain2<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<TState, IUpdateOperation<TState>> storageAdaptor;

        //constructor method
        public TransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<TState, IUpdateOperation<TState>> storageAdaptor,
            SerializationManager sm
            )
        {
            this.storageAdaptor = storageAdaptor;
            storageAdaptor.ApplicationFunction = (state, update) =>
            {
                update.Execute(state);
            };
            this.sm = sm;
        }

        private SerializationManager sm;

        public async Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            return op.Execute(await storageAdaptor.GetState());
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            // TODO improve api to avoid this extra copy

            var state = await storageAdaptor.GetState();

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            await storageAdaptor.RaiseEvent(new MixedOperationWrapper<TState, TReturn> { Operation = op });

            return result;
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            return storageAdaptor.RaiseEvent(op);
        }
    }
}