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
    public class TransactionalJournaledStateGrainBucket<TState> : Grain, ITransactionalJournaledStateGrainBucket<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<Dictionary<string, TState>, IUpdateOperation<TState>> store;
        private readonly Logger logger;

        //constructor method
        public TransactionalJournaledStateGrainBucket(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState<Dictionary<string,TState>, IUpdateOperation<TState>> store,
            SerializationManager sm,
            Factory<string, Logger> loggerFactory
            )
        {
            this.store = store;
            store.ApplicationFunction = (bucketstate, op) =>
            {
                TState state;
                if (!bucketstate.TryGetValue(op.Key, out state))
                {
                    bucketstate.Add(op.Key, state = new TState());
                }
                op.Execute(state);
            };
            this.sm = sm;
            logger = loggerFactory("Operations");
        }

        private SerializationManager sm;

        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxRead {op.TargetName(settings)} {op.GetType().Name}");

            var bucketstate = store.State;

            TState state;
            if (!bucketstate.TryGetValue(op.Key, out state))
            {
                state = new TState();
            }

            return Task.FromResult(op.Execute(state));
        }

        public Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} TxUpdate {op.TargetName(settings)} {op.GetType().Name}");

            // TODO improve api to avoid this extra copy

            var bucketstate = store.State;

            TState state;
            if (!bucketstate.TryGetValue(op.Key, out state))
            {
                state = new TState();
            }
            else
            {
                state = (TState)sm.DeepCopy(state);
            }

            var result = op.Execute(state);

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