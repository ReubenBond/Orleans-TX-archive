using System;
using System.Threading.Tasks;
using Orleans;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;
using Orleans.EventSourcing.Transactions;
using Orleans.Concurrency;

namespace UnitTests.Grains
{
    [Serializable]
    public class JournaledGrainData2
    {
        public int Value { get; set; }


        [Serializable]
        public struct AddOperation
        {
            public int NumberToAdd { get; set; }
            public bool Throw { get; set; }
        }
        public int Apply(AddOperation op)
        {
            Value += op.NumberToAdd;

            if (op.Throw)
                throw new Exception($"{GetType().Name} test exception");

            return Value;
        }

        [Serializable]
        public struct SetOperation
        {
            public int NewValue { get; set; }
        }
        public void Apply(SetOperation op)
        {
            Value = op.NewValue;
        }

        [Serializable]
        public struct ReadOperation
        {
        }
        public int Apply(ReadOperation op)
        {
            return Value;
        }


        public override string ToString()
        {
            return Value.ToString();
        }
    }


    [Reentrant] // TODO once we fix lock acquisition on message processing, remove this
    public class JournaledStateTxGrain2 : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalJournaledState2<JournaledGrainData2, ValueType> data;

        public JournaledStateTxGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.StateStorageLogConsistency,
                StorageName = TransactionTestConstants.TransactionStore
            )]
            ITransactionalJournaledState2<JournaledGrainData2, ValueType> data)
        {
            this.data = data;
        }

        public Task Set(int newValue)
        {
            return data.PerformUpdate(new JournaledGrainData2.SetOperation() { NewValue = newValue });
        }

        public Task<int> Add(int numberToAdd)
        {
            return data.PerformUpdate<int>(new JournaledGrainData2.AddOperation() { NumberToAdd = numberToAdd });
        }

        public Task<int> Get()
        {
            return data.PerformRead<int>(new JournaledGrainData2.ReadOperation());
        }

        public Task<int> AddAndThrow(int numberToAdd)
        {
            return data.PerformUpdate<int>(new JournaledGrainData2.AddOperation() { NumberToAdd = numberToAdd, Throw = true });
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return Task.CompletedTask;
        }

    }




}
