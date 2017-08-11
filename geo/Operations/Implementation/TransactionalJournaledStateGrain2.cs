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
    public class TransactionalJournaledStateGrain2<TState> : Grain, IRemindable, ITransactionalJournaledStateGrain2<TState>
        where TState : class, new()
    {
        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState2<TState, IUpdateOperation<TState>> storageAdaptor;

        //constructor method
        public TransactionalJournaledStateGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
            ITransactionalJournaledState2<TState, IUpdateOperation<TState>> storageAdaptor,
            SerializationManager sm
            )
        {
            this.storageAdaptor = storageAdaptor;
            storageAdaptor.ApplicationFunction = (state, update) =>
            {
                update.Execute(state);
            };
            this.sm = sm;
        }

        private SerializationManager sm;

        public async Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            return op.Execute(await storageAdaptor.GetState());
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            // TODO improve api to avoid this extra copy

            var state = await storageAdaptor.GetState();

            var copiedState = (TState)sm.DeepCopy(state);

            var result = op.Execute(copiedState);

            await storageAdaptor.RaiseEvent(new MixedOperationWrapper<TState, TReturn> { Operation = op });

            return result;
        }

        // TODO Is this actually being called?
        Task IRemindable.ReceiveReminder(string reminderName, TickStatus status)
        {
            Console.WriteLine("Thanks for reminding me -- I almost forgot!");
            return Task.CompletedTask;
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if(op is IQueueOperation)
            {
                RegisterOrUpdateReminder("queue", TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
            }

            return storageAdaptor.RaiseEvent(op);
        }
    }
}