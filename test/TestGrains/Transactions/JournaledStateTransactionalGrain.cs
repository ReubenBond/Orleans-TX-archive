using System;
using System.Threading.Tasks;
using Orleans;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Orleans.EventSourcing.Transactions;

namespace UnitTests.Grains
{
    [Serializable]
    public class JournaledGrainData
    {
        public int Value { get; set; }


        public void Apply(AddEvent addEvent)
        {
            Value += addEvent.NumberToAdd;
        }

        public void Apply(SetEvent setEvent)
        {
            Value = setEvent.NewValue;
        }

        public override string ToString()
        {
            return Value.ToString();
        }
    }


    // marker interface for all events that affect JournaledGrainData
    public interface IJournaledGrainDataEvent { }

    [Serializable]
    public class AddEvent : IJournaledGrainDataEvent { public int NumberToAdd { get; set; } }

    [Serializable]
    public class SetEvent : IJournaledGrainDataEvent { public int NewValue { get; set; } }


    public class JournaledStateTransactionalGrain : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data;

        public JournaledStateTransactionalGrain(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.StateStorageLogConsistency,
                StorageName = TransactionTestConstants.TransactionStore
            )]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
            this.data.ApplicationFunction = ApplicationFunction;
        }

        public Task Set(int newValue)
        {
            data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return Task.CompletedTask;
        }

        public Task<int> Add(int numberToAdd)
        {
            data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            return Task.FromResult(data.State.Value);
        }

        public Task<int> Get()
        {
            return Task.FromResult<int>(this.data.State.Value);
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
