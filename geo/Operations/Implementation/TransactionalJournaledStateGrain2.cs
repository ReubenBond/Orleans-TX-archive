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

namespace Operations.Implementation
{
    [Reentrant]
    public class TransactionalJournaledStateGrain2 : Grain, ITransactionalJournaledStateGrain2
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<PartitionState, IStorageOperation> store;
        private readonly Logger logger;
        private Coordinator coordinator;

        //constructor method
        public TransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<PartitionState, IStorageOperation> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            store.OperationSemantics = BucketSemantics.Instance;
            logger = loggerFactory("Operations");
        }

        public override Task OnActivateAsync()
        {
            store.logIdentity = this.GetPrimaryKeyString();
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

        public Task<TResult> Read<TState,TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState:class,new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
            {
                return ReadAndLog(op, settings);
            }
            else
            {
                return store.PerformRead<TResult>(op);
            }
        }
        private async Task<TResult> ReadAndLog<TState, TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxRead   tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            var result = await store.PerformRead<TResult>(op);


            return result;
        }

        public Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
            {
                return UpdateAndLog(op, settings);
            }
            else
            {
                return store.PerformUpdate<TResult>(op);
            }
        }

        private async Task<TResult> UpdateAndLog<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            var result = await store.PerformUpdate<TResult>(op);


            return result;
        }


        public Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }

        public Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
            {
                return ReadAndLog(op, settings);
            }
            else
            {
                return store.PerformRead<TResult>(op);
            }
        }
        private async Task<TResult> ReadAndLog<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxRead   tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            var result = await store.PerformRead<TResult>(op);


            return result;
        }

        public Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
            {
                return UpdateAndLog(op, settings);
            }
            else
            {
                return store.PerformUpdate<TResult>(op);
            }
        }

        private async Task<TResult> UpdateAndLog<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            var result = await store.PerformUpdate<TResult>(op);


            return result;
        }


        public Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} {store.logIdentity} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }


    }
}