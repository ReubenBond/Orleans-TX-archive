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
        private readonly ITransactionalJournaledState2<JournaledGrainData, IJournaledGrainDataEvent> data;

        // override the constructor to change the configuration parameters
        public JournaledStateTxGrain2CustomStorage(
            [TransactionalJournaledState(
                StorageName = TransactionTestConstants.CustomStorage
            )]
            ITransactionalJournaledState2<JournaledGrainData, IJournaledGrainDataEvent> data)
        {
            this.data = data;
            this.data.ApplicationFunction = ApplicationFunction;
        }

        public Task Set(int newValue)
        {
            this.data.RaiseEvent(new SetEvent() { NewValue = newValue });
            return Task.CompletedTask;
        }

        public async Task<int> Add(int numberToAdd)
        {
            await this.data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
            return (await data.GetState()).Value;
        }

        public async Task<int> Get()
        {
            return (await this.data.GetState()).Value;
        }

        public async Task<int> AddAndThrow(int numberToAdd)
        {
            await this.data.RaiseEvent(new AddEvent() { NumberToAdd = numberToAdd });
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
