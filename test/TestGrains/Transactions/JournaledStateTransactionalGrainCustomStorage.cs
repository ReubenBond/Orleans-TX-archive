using Orleans;
using Orleans.EventSourcing.Transactions;
using System;
using System.Threading.Tasks;
using Orleans.Transactions.Tests;
using UnitTests.GrainInterfaces;

namespace UnitTests.Grains
{
    public class JournaledStateTransactionalGrainCustomStorage : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTransactionalGrainCustomStorage(
            [TransactionalJournaledState(
                StorageName = TransactionTestConstants.CustomStorage
            )]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
            this.data.ApplicationFunction = ApplicationFunction;
        }

        public Task Set(int newValue)
        {
            this.data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return Task.CompletedTask;
        }

        public Task<int> Add(int numberToAdd)
        {
            this.data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            return Task.FromResult(data.State.Value);
        }

        public Task<int> Get()
        {
            return Task.FromResult<int>(this.data.State.Value);
        }

        public Task<int> AddAndThrow(int numberToAdd)
        {
            this.data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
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
