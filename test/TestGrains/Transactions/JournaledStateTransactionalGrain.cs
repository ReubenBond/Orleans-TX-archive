
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;
using Orleans.Transactions;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Orleans.EventSourcing.Transactions;
using Orleans.Concurrency;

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
    }


    // marker interface for all events that affect JournaledGrainData
    public interface IJournaledGrainDataEvent { }

    [Serializable]
    public class AddEvent : IJournaledGrainDataEvent { public int NumberToAdd { get; set; } }

    [Serializable]
    public class SetEvent : IJournaledGrainDataEvent { public int NewValue { get; set; } }


    [Reentrant]
    public class JournaledStateTransactionalGrain : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data;

        public JournaledStateTransactionalGrain(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.StateStorageLogConsistency,
                StorageProviderName = TransactionTestConstants.TransactionStore
            )]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
        }

        public Task Set(int newValue)
        {
            data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return Task.CompletedTask;
        }

        public async Task<int> Add(int numberToAdd)
        {
            await data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            return  (await data.GetState()).Value;
        }

        public async Task<int> Get()
        {
            return (await this.data.GetState()).Value;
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
    }


 

}
