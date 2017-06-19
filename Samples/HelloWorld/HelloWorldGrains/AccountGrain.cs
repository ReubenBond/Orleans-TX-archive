using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.EventSourcing.Transactions;

namespace HelloWorld.Grains
{

    [Serializable]
    public class AccountState
    {
        public int Balance { get; set; }


        public void Apply(UpdateEvent updateEvent)
        {
            Balance += updateEvent.Change;
        }
    }


    [Serializable]
    public class UpdateEvent  { public int Change { get; set; } }


    public class AccountGrain : Grain, IAccountGrain
    {

        // the name of the owner of the bank account
        string ownerName;



        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<AccountState, UpdateEvent> storageAdaptor;



        //constructor method
        public AccountGrain([TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageProviderName = "Default"
            )]
        ITransactionalJournaledState<AccountState, UpdateEvent> storageAdaptor
            )
        {
            this.storageAdaptor = storageAdaptor;
        }

        //deposit method
        public Task Deposit(int amount)
        {
            storageAdaptor.RaiseEvent(new UpdateEvent() { Change = amount });
            return Task.CompletedTask;
        }


        //returns the name of the owner of the account
        public Task<string> OwnerName()
        {
            return Task.FromResult(this.ownerName);
        }

        //changes the name of the owner of the account
        public Task SetName(string ownerName)
        {
            this.ownerName = ownerName;
            return Task.CompletedTask;
        }

        //withdrawal method
        public Task<bool> TryWithdraw(int amount)
        {
            var currentBalance = storageAdaptor.State.Balance;
            if (currentBalance <= amount)
            {
                storageAdaptor.RaiseEvent(new UpdateEvent() { Change = -amount });
                return Task.FromResult(true);
            }
            else
            {
                return Task.FromResult(false);
            }
        }
    }
}
