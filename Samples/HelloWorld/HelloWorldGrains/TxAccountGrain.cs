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

    public class TxAccountGrain : Grain, IAccountGrain
    {

        // this is the facet representing the persisted state of this account
        private readonly ITransactionalJournaledState<AccountState, AccountEvent> storageAdaptor;



        //constructor method
        public TxAccountGrain([TransactionalJournaledState(
                LogConsistencyProviderName = "Default",
                StorageProviderName = "Default"
            )]
        ITransactionalJournaledState<AccountState, AccountEvent> storageAdaptor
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
        public async Task Deposit(int amount)
        {
            storageAdaptor.RaiseEvent(new RelativeUpdateEvent() { Change = amount });
        }

        //withdrawal method
        public Task<bool> TryWithdraw(int amount)
        {
            var currentBalance = storageAdaptor.State.Balance;
            if (currentBalance <= amount)
            {
                storageAdaptor.RaiseEvent(new RelativeUpdateEvent() { Change = -amount });
                return Task.FromResult(true);
            }
            else
            {
                return Task.FromResult(false);
            }
        }

        //deposit method
        public async Task Set(int amount)
        {
            storageAdaptor.RaiseEvent(new AbsoluteUpdateEvent() { Value = amount });
        }
    }
}
