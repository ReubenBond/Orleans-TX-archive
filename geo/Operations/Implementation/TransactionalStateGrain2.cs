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

namespace Operations.Implementation
{
    [Reentrant]
    public class TransactionalStateGrain2 : Grain, ITransactionalStateGrain2
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalState2<PartitionState> store;
        private readonly Logger logger;
        private Coordinator coordinator;

        //constructor method
        public TransactionalStateGrain2(
            [TransactionalState("Default")]
            ITransactionalState2<PartitionState> store,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            logger = loggerFactory("Operations");
        }

        public override Task OnActivateAsync()
        {
            coordinator = new Coordinator(logger, this.GetPrimaryKeyString(), GrainFactory, this);
            return Task.CompletedTask;
        }

        public Task<Result<TResult>> CausalComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.CausalComposition(op, settings);
        }

        public Task<Result<TResult>> AtomicComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.AtomicComposition(op, settings);
        }

        public Task<Result<TResult>> SerializableComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.SerializableComposition(op, settings);
        }

        public Task<TResult> Read<TState,TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class,new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead   {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformRead(state => state.Apply(op));
        }

        public Task<TResult> Update<TState,TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(state => state.Apply(op));
        }

        public Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(state => state.Apply(op));
        }

        public Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead   {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformRead(state => state.Apply(op));
        }

        public Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(state => state.Apply(op));
        }

        public Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(state => state.Apply(op));
        }
    }
}