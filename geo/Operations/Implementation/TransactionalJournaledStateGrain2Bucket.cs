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
        private readonly ITransactionalJournaledState2<Bucket, IStorageOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public TransactionalJournaledStateGrain2Bucket(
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

            public TResult Apply<TResult>(IReadOperation<TState, TResult> op)
            {
                TState state;
                if (!Entries.TryGetValue(op.Key, out state))
                {
                    state = new TState();
                }
                return op.Execute(state);
            }

            public void Apply(IUpdateOperation<TState> op)
            {
                TState state;
                if (!Entries.TryGetValue(op.Key, out state))
                {
                    Entries.Add(op.Key, state = new TState());
                }
                op.Execute(state);
            }

            public TResult Apply<TResult>(IUpdateOperation<TState, TResult> op)
            {
                TState state;
                if (!Entries.TryGetValue(op.Key, out state))
                {
                    Entries.Add(op.Key, state = new TState());
                }
                return op.Execute(state);
            }
        }

        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformRead<TResult>(op);
        }

        public Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate<TResult>(op);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }
    }
}