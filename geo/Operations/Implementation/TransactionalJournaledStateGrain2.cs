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

        //constructor method
        public TransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<TState, IUpdateOperation<TState>> store,
            SerializationManager sm
            )
        {
            this.store = store;
            store.ApplicationFunction = (state, update) =>
            {
                update.Execute(state);
            };
            this.sm = sm;
        }

        private SerializationManager sm;

        public async Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            var state = await store.GetState();

            var copiedState = (TState)sm.DeepCopy(state);

            return op.Execute(copiedState);
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            var state = await store.GetState();

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            await store.RaiseEvent(new MixedOperationWrapper<TState, TReturn> { Operation = op });

            return result;
        }

        public async Task Dequeue(Object stateInfo)
        {
            // Get our queue name.
            var queueName = this.GetPrimaryKeyString();

            // Get the operations client.
            var operationsClientContext = OperationsClient.GetContext(GrainImplementations.TransactionalJournaledState, GrainFactory);

            // Dequeue the item in the queue.
            var queuedOperation = await operationsClientContext.Perform(new DequeueOperation {
                QueueName = queueName
            });

            if (queuedOperation != null)
            {
                // Issue the operation, which may enqueue more work as a result.
                await queuedOperation.Item1.Invoke(operationsClientContext);

                if (queuedOperation.Item2 > 0)
                {
                    // If there are more items in the queue, then schedule another run.
                    await ScheduleDequeue();
                }
            }
        }

        public async Task ScheduleDequeue()
        {
            RegisterTimer(this.Dequeue, null, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
        }

        // TODO: This should be able to be async; why does it hang?
        public async Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            // If this is an enqueue operation, register a timer to fire at the grain where the
            // enqueue operation occurs.
            if (op is IEnqueueOperation)
            {
                await ScheduleDequeue();
            }

            await store.RaiseEvent(new UpdateOperationWrapper<TState> { Operation = op });

            return;
        }
    }
}