using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace Operations.Implementation
{



    public class GenericTxStorageGrain<TState> : Grain, IGenericTxStorageGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<TState, IStorageUpdate<TState>> storageAdaptor;

        //constructor method
        public GenericTxStorageGrain([TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageProviderName = "Default"
            )]
        ITransactionalJournaledState<TState, IStorageUpdate<TState>> storageAdaptor
            )
        {
            this.storageAdaptor = storageAdaptor;
            storageAdaptor.ApplicationFunction = (state, update) => update.ApplyTo(state);
        }

        public Task<TReturn> Read<TReturn>(StorageReadOperation<TState, TReturn> op)
        {
            return Task.FromResult(op.Read(storageAdaptor.State));
        }

        public Task<TReturn> Update<TReturn>(StorageUpdateOperation<TState, TReturn> op)
        {
            // TODO this is not safe - must copy state first, or better: revise interface to suport retval
            var state = storageAdaptor.State;

            var result = op.Update(state);

            storageAdaptor.RaiseEvent(op);

            return Task.FromResult(result);
        }
    }
}
