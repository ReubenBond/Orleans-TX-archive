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
    public class TransactionalJournaledStateGrain<TState> : Grain, ITransactionalJournaledStateGrain<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<TState, IUpdateOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public TransactionalJournaledStateGrain(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState<TState, IUpdateOperation<TState>> store,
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

        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(op.Execute(store.State));
        }

        public Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            // TODO improve api to avoid this extra copy

            var state = store.State;

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            store.RaiseEvent(new UpdateOperationWrapper<TState, TResult> { Operation = op });

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            store.RaiseEvent(op);

            return Task.CompletedTask;
        }
    }
}