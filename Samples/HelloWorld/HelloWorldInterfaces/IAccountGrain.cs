using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace HelloWorld.Interfaces
{
    /// <summary>
    /// Orleans grain communication interface that will save all greetings
    /// </summary>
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
