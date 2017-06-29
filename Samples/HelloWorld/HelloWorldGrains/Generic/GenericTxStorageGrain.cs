using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace Operations
{



    public class GenericTxStorageGrain<TState> : Grain, IGenericTxStorageGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<TState, IUpdate<TState>> storageAdaptor;

        //constructor method
        public GenericTxStorageGrain([TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageProviderName = "Default"
            )]
        ITransactionalJournaledState<TState, IUpdate<TState>> storageAdaptor
            )
        {
            this.storageAdaptor = storageAdaptor;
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
