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
    public class ValueTransactionalJournaledStateGrain2Bucket<TState> : Grain, IValueTransactionalJournaledStateGrain2Bucket<TState>
        where TState : struct
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<Bucket, IStorageOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public ValueTransactionalJournaledStateGrain2Bucket(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<Bucket, IStorageOperation<TState>> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            logger = loggerFactory("Operations");
        }

        [Serializable]
        public class Bucket
        {
            public Dictionary<string, TState> Entries { get; set; } = new Dictionary<string, TState>();

            public TResult Apply<TResult>(IReadValueOperation<TState, TResult> op)
            {
                TState state;
                Entries.TryGetValue(op.Key, out state);
                return op.Execute(state);
            }

            public void Apply(IUpdateValueOperation<TState> op)
            {
                TState state;
                Entries.TryGetValue(op.Key, out state);
                op.Execute(state, out var newState);
                Entries[op.Key] = newState;
            }

            public TResult Apply<TResult>(IUpdateValueOperation<TState, TResult> op)
            {
                TState state;
                Entries.TryGetValue(op.Key, out state);
                var result = op.Execute(state, out var newState);
                Entries[op.Key] = newState;
                return result;
            }
        }

        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformRead<TResult>(op);
        }

        public Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate<TResult>(op);
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }
    }
}