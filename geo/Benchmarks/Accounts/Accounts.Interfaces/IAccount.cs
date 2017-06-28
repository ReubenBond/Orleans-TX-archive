using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Accounts.Interfaces
{
    
    public interface IAccountGrain : Orleans.IGrainWithGuidKey
    {

        [Transaction(TransactionOption.Required)]
        Task Deposit(int amount);

        [Transaction(TransactionOption.Required)]
        Task<int> CheckBalance();

        [Transaction(TransactionOption.Required)]
        Task<bool> TryWithdraw(int amount);


    }
}
