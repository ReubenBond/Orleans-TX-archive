using System;
using System.Threading.Tasks;
using Orleans;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Orleans.EventSourcing.Transactions;
using Orleans.Concurrency;

namespace UnitTests.Grains
{
    
 
    [Reentrant] // TODO once we fix lock acquisition on message processing, remove this
    public class JournaledStateTransactionalGrain2 : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalJournaledState2<JournaledGrainData, IJournaledGrainDataEvent> data;

        public JournaledStateTransactionalGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.StateStorageLogConsistency,
                StorageName = TransactionTestConstants.TransactionStore
            )]
            ITransactionalJournaledState2<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
            this.data.ApplicationFunction = ApplicationFunction;
        }

        public Task Set(int newValue)
        {
            data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return Task.CompletedTask;
        }

        public async Task<int> Add(int numberToAdd)
        {
            await data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            var state = await data.GetState();
            return state.Value;
        }

        public async Task<int> Get()
        {
            return (await data.GetState()).Value;
        }

        public Task<int> AddAndThrow(int numberToAdd)
        {
            data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            throw new Exception($"{GetType().Name} test exception");
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return Task.CompletedTask;
        }

        private static void ApplicationFunction(JournaledGrainData state, IJournaledGrainDataEvent @event)
        {
            dynamic s = state;
            dynamic e = @event;
            s.Apply(e);
        }
    }




}
