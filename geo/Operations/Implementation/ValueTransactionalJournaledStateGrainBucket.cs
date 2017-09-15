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
    public class ValueTransactionalJournaledStateGrainBucket<TState> : Grain, IValueTransactionalJournaledStateGrainBucket<TState>
        where TState : struct
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<ValueBucket<TState>, IStorageOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public ValueTransactionalJournaledStateGrainBucket(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState<ValueBucket<TState>, IStorageOperation<TState>> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            this.sm = sm;
            logger = loggerFactory("Operations");
        }

        private SerializationManager sm;

        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(store.State.Apply(op));
        }

        public Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            var result = store.State.ApplyWithoutEffect(op, sm);

            store.RaiseEvent(op);

            return Task.FromResult(result);
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            store.RaiseEvent(op);

            return Task.CompletedTask;
        }
    }
}