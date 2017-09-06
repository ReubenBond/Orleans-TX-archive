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
    public class TransactionalJournaledStateGrain2<TState> : Grain, ITransactionalJournaledStateGrain2<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<TState, IUpdateOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public TransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<TState, IUpdateOperation<TState>> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            store.ApplicationFunction = (state, update) =>
            {
                update.Execute(state);
            };
            this.sm = sm;
            logger = loggerFactory("Operations");
        }

        private SerializationManager sm;

        public async Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            var state = await store.GetState();
            return op.Execute(state);
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxMixed {op.TargetName(settings)} {op.GetType().Name}");

            // TODO improve api to avoid this extra copy

            var state = await store.GetState();

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            await store.RaiseEvent(new MixedOperationWrapper<TState, TReturn> { Operation = op });

            return result;
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.RaiseEvent(op);
        }
    }
}