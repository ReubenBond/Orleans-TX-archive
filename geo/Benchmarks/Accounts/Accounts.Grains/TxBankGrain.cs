using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Accounts.Interfaces;
using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing.Transactions;

namespace Accounts.Grains
{
    [StatelessWorker]
    public class TxBankGrain : Grain, IBankGrain
    {


        public Task<bool> TryTransferTransactional(Guid fromAccount, Guid toAccount, int ammount)
        {
            return TryTransfer(fromAccount, toAccount, ammount);
        }
        public Task<bool> TryTransferNonTransactional(Guid fromAccount, Guid toAccount, int ammount)
        {
            return TryTransfer(fromAccount, toAccount, ammount);
        }

        public async Task SetBalance(Guid toAccount, int amount)
        {
            var AccountToDepositTo = GrainFactory.GetGrain<IAccountGrain>(toAccount);
            await AccountToDepositTo.SetBalance(amount);             
        }
        
        public async Task Deposit(Guid toAccount, int amount)
        {
            var AccountToDepositTo = GrainFactory.GetGrain<IAccountGrain>(toAccount);
            await AccountToDepositTo.Deposit(amount);
        }

        public async Task TransactionalSetBalance(Guid toAccount, int amount)
        {
            var AccountToDepositTo = GrainFactory.GetGrain<ITransactionalAccountGrain>(toAccount);
            await AccountToDepositTo.SetBalance(amount);
        }

        public async Task<bool> TryTransfer(Guid fromAccount, Guid toAccount, int ammount)
        {
            var AccountToWithdrawFrom = GrainFactory.GetGrain<ITransactionalAccountGrain>(fromAccount);
            var AccountToDepostTo = GrainFactory.GetGrain<ITransactionalAccountGrain>(toAccount);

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
