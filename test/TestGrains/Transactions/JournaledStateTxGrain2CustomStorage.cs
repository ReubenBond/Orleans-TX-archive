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
        private readonly ITransactionalJournaledState2<JournaledGrainData2, ValueType> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTxGrain2CustomStorage(
            [TransactionalJournaledState(
                StorageName = TransactionTestConstants.CustomStorage2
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
