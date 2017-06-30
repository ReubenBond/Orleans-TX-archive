using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Serialization;
using Orleans.Transactions;

namespace GeoBenchmarks.Operations.Implementation
{



    public class TransactionalStateGrain<TState> : Grain, ITransactionalStateGrain<TState>, IStorageGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalState<TState> storageAdaptor;

        //constructor method
        public TransactionalStateGrain(
            [TransactionalJournaledState(
                StorageProviderName = "Default"
            )]
            ITransactionalState<TState> storageAdaptor
            )
        {
            this.storageAdaptor = storageAdaptor;
        }

        private SerializationManager sm;

        public Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            return Task.FromResult(op.Execute(storageAdaptor.State));
        }

        public Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            var result = op.Execute(storageAdaptor.State);

            storageAdaptor.Save();

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            op.Execute(storageAdaptor.State);

            storageAdaptor.Save();

            return Task.CompletedTask;
        }
    }
}