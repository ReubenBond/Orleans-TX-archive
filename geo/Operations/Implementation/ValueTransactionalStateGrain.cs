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
using Orleans.Runtime;

namespace GeoBenchmarks.Operations.Implementation
{
    [Reentrant]
    public class ValueTransactionalStateGrain<TState> : Grain, IValueTransactionalStateGrain<TState>, IValueStorageGrain<TState>
        where TState : struct
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalState<Box<TState>> store;
        private readonly Logger logger;

        //constructor method
        public ValueTransactionalStateGrain(
            [TransactionalState("Default")]
            ITransactionalState<Box<TState>> store,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            logger = loggerFactory("Operations");
        }

        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(op.Execute(store.State.State));
        }

        public Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            var state = store.State;

            var result = op.Execute(state.State, out var newState);

            state.State = newState;

            store.Save();

            return Task.FromResult(result);
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            var state = store.State;

            op.Execute(state.State, out var newState);

            state.State = newState;

            store.Save();

            return Task.CompletedTask;
        }
    }
}