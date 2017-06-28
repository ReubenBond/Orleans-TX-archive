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
    public class AccountState
    {
        public int Balance { get; set; } = 0;


        public void Apply(UpdateEvent updateEvent)
        {
            Balance += updateEvent.Change;
        }
    }


    [Serializable]
    public class UpdateEvent { public int Change { get; set; } }


    public class AccountGrain : Grain, IAccountGrain
    {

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

        public Task<int> CheckBalance()
        {
            var currentBalance = storageAdaptor.State.Balance;
            return Task.FromResult(currentBalance);
        }

        //deposit method
        public Task Deposit(int amount)
        {
            storageAdaptor.RaiseEvent(new UpdateEvent() { Change = amount });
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
