using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HelloWorld.Interfaces;
using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing.Transactions;

namespace HelloWorld.Grains
{
    [StatelessWorker]
    [Reentrant]
    public class BankGrain : Grain, IBankGrain
    {
      

        public async Task<bool> TryTransfer(Guid fromAccount, Guid toAccount, int ammount)
        {
            var AccountToWithdrawFrom = GrainClient.GrainFactory.GetGrain<IAccountGrain>(fromAccount);
            var AccountToDepostTo = GrainClient.GrainFactory.GetGrain<IAccountGrain>(toAccount);
            
            if (await AccountToWithdrawFrom.TryWithdraw(ammount))
            {
                await AccountToDepostTo.Deposit(ammount);
                return true;
            }
            else
            {
                return false;
            }

        }

       
    }

}
