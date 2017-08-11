using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Serialization;
using Orleans.Transactions;
using Orleans.Concurrency;

namespace GeoBenchmarks.Operations.Implementation
{
    [Reentrant]
    public class TransactionalStateGrain<TState> : Grain, ITransactionalStateGrain<TState>, IStorageGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalState<TState> store;

        //constructor method
        public TransactionalStateGrain(
            [TransactionalState("Default")]
            ITransactionalState<TState> store
            )
        {
            this.store = store;
        }

        public Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            return Task.FromResult(op.Execute(store.State));
        }

        public Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            var result = op.Execute(store.State);

            store.Save();

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            op.Execute(store.State);

            store.Save();

            return Task.CompletedTask;
        }
    }
}