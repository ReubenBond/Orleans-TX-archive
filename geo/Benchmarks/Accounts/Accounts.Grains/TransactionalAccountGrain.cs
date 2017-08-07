using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Accounts.Interfaces;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace Accounts.Grains
{

    [Serializable]
    public class TransactionalAccountState
    {
        public int Balance { get; set; } = 0;


        public void Apply(UpdateEvent updateEvent)
        {
            Balance = updateEvent.Change;
        }
    }


    [Serializable]
    public class UpdateEvent { public int Change { get; set; } }


    public class TransactionalAccountGrain : Grain, ITransactionalAccountGrain
    {

        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<TransactionalAccountState, UpdateEvent> storageAdaptor;



        //constructor method
        public TransactionalAccountGrain([TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageName = "Default"
            )]
        ITransactionalJournaledState<TransactionalAccountState, UpdateEvent> storageAdaptor
            )
        {
            this.storageAdaptor = storageAdaptor;
        }

        public Task<int> CheckBalance()
        {
            var currentBalance = storageAdaptor.State.Balance;
            return Task.FromResult(currentBalance);
        }

        //set balance method
        public Task SetBalance(int amount)
        {
            storageAdaptor.RaiseEvent(new UpdateEvent() { Change = amount });
            return Task.CompletedTask;
        }

        public Task Deposit(int amount)
        {
            var currentBalance = storageAdaptor.State.Balance;

            storageAdaptor.RaiseEvent(new UpdateEvent() { Change = currentBalance + amount });
            return Task.CompletedTask;
        }

        //withdrawal method
        public Task<bool> TryWithdraw(int amount)
        {
            var currentBalance = storageAdaptor.State.Balance;
            if (currentBalance <= amount)
            {
                storageAdaptor.RaiseEvent(new UpdateEvent() { Change = currentBalance - amount });
                return Task.FromResult(true);
            }
            else
            {
                return Task.FromResult(false);
            }
        }
    }
}
