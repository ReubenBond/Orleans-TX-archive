using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Serialization;
using Orleans.Concurrency;
using Orleans.Runtime;

namespace GeoBenchmarks.Operations.Implementation
{
    [Reentrant]
    public class TransactionalJournaledStateGrain2Bucket<TState> : Grain, ITransactionalJournaledStateGrain2Bucket<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<ObjectBucket<TState>, IStorageOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public TransactionalJournaledStateGrain2Bucket(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<ObjectBucket<TState>, IStorageOperation<TState>> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            store.OperationSemantics = StorageOperationOnContainer<TState>.Instance;
            logger = loggerFactory("Operations");
        }

      
        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformRead<TResult>(op);
        }

        public Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate<TResult>(op);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }
    }
}