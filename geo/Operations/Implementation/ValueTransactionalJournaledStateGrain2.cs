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
    public class ValueTransactionalJournaledStateGrain2<TState> : Grain, IValueTransactionalJournaledStateGrain2<TState>
        where TState : struct
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<Box<TState>, IStorageOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public ValueTransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<Box<TState>, IStorageOperation<TState>> store,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            store.OperationSemantics = StorageOperationOnContainer<TState>.Instance;
            logger = loggerFactory("Operations");
        }


        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                return ReadAndLog(op, settings);
            else
                return store.PerformRead<TResult>(op);
        }

        private async Task<TResult> ReadAndLog<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            var result = await store.PerformRead<TResult>(op);

            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name} {result}");

            return result;
        }

        public Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                return UpdateAndLog(op, settings);
            else
                return store.PerformUpdate<TResult>(op);
        }

        private async Task<TResult> UpdateAndLog<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            var result = await store.PerformUpdate<TResult>(op);

            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name} {result}");

            return result;
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate tx={store.CurrentTransactionId} {op.TargetName(settings)} {op.GetType().Name}");

            return store.PerformUpdate(op);
        }
    }


}