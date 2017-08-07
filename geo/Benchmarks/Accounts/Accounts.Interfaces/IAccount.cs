using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Accounts.Interfaces
{
    
    public interface ITransactionalAccountGrain : Orleans.IGrainWithGuidKey
    {
        [Transaction(TransactionOption.Required)]
        Task SetBalance(int amount);

        [Transaction(TransactionOption.Required)]
        Task Deposit(int amount);

        [Transaction(TransactionOption.Required)]
        Task<int> CheckBalance();

        [Transaction(TransactionOption.Required)]
        Task<bool> TryWithdraw(int amount);


    }

    public interface IAccountGrain : Orleans.IGrainWithGuidKey
    {
        Task SetBalance(int amount);
        Task Deposit(int amount);
    }
}
