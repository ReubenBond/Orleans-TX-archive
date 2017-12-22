using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing.Transactions;
using System;
using System.Threading.Tasks;
using Test.TransactionsTests;
using UnitTests.GrainInterfaces;

namespace UnitTests.Grains
{
    [Reentrant] // TODO once we fix lock acquisition on message processing, remove this
    public class JournaledStateTxGrain2CustomStorage : Grain, ITransactionTestGrain
    {
        private readonly ITransactionalState2<JournaledGrainData2> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTxGrain2CustomStorage(
            [TransactionalJournaledState(
                StorageName = TransactionTestConstants.CustomStorage2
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
