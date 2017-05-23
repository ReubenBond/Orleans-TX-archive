
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;
using Orleans.Transactions;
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
            [TransactionalJournaledState(StorageProviderName = TransactionTestConstants.TransactionStore)]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
        }

        public Task Set(int newValue)
        {
            data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return TaskDone.Done;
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
            return TaskDone.Done;
        }
    }


    public class JournaledStateTransactionalGrainCustomStorage : JournaledStateTransactionalGrain, ITransactionTestGrain,

        // very simple temporary solution : grain implements the storage API directly 
        // we should replace this with some appropriate configuration scheme
        ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>

    {
        private readonly ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTransactionalGrainCustomStorage(
            [TransactionalJournaledState(LogConsistencyProviderName = "CustomStorage")]
            ITransactionalJournaledState<JournaledGrainData, IJournaledGrainDataEvent> data)
             : base(data)
        {
        }

        // for testing purposes we are faking this custom transactional storage provider using a grain
        // that has the same GUID key

        private ICustomTransactionalStorageGrain<JournaledGrainData, IJournaledGrainDataEvent> MyStorageGrain()
        {
            return GrainFactory.GetGrain<ICustomTransactionalStorageGrain<JournaledGrainData, IJournaledGrainDataEvent>>(this.GetPrimaryKey());
        }

        Task<TransactionalStorageLoadResponse<JournaledGrainData, IJournaledGrainDataEvent>> ICustomTransactionalStorage<JournaledGrainData, IJournaledGrainDataEvent>.Load()
        {
            return MyStorageGrain().Load();
        }

        public Task<string> UpdateStorage(string expectedETag, string jsonMetaData, Dictionary<string, IJournaledGrainDataEvent> prepare, List<string> confirm, HashSet<string> cancel)
        {
            return MyStorageGrain().UpdateStorage(expectedETag, jsonMetaData, prepare, confirm, cancel);
        }
    }

}
