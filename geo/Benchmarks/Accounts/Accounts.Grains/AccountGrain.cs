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
    }
    
    public class AccountGrain : Grain<AccountState>, IAccountGrain
    {

        //deposit method
        public async Task Deposit(int amount)
        {
            State.Balance = amount + State.Balance;
            await WriteStateAsync();
        }

        //set balance method
        public async Task SetBalance(int amount)
        {
            State.Balance = amount;
            await WriteStateAsync();
        }

    }
}
