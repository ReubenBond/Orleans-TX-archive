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


        public override string ToString()
        {
            return Value.ToString();
        }
    }


    [Reentrant] // TODO once we fix lock acquisition on message processing, remove this
    public class JournaledStateTxGrain2 : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalState2<JournaledGrainData2> data;

        public JournaledStateTxGrain2(
            [TransactionalJournaledState(
                LogConsistencyProviderName = TransactionTestConstants.StateStorageLogConsistency,
                StorageName = TransactionTestConstants.TransactionStore
            )]
            ITransactionalState2<JournaledGrainData2> data)
        {
            this.data = data;
        }

        public Task Set(int newValue)
        {
            return data.PerformUpdate(state => state.Value = newValue);
        }

        public Task<int> Add(int numberToAdd)
        {
            return data.PerformUpdate<int>(state => state.Value += numberToAdd);
        }

        public Task<int> Get()
        {
            return data.PerformRead<int>(state => state.Value);
        }

        public Task<int> AddAndThrow(int numberToAdd)
        {
            return data.PerformUpdate<int>(state => {
                state.Value += numberToAdd;
                throw new Exception($"{GetType().Name} test exception");
            });
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return Task.CompletedTask;
        }

    }




}
