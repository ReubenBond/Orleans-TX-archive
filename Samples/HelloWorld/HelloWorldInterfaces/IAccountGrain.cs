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

        // The name of the person owning the bank account.
        Task<string> OwnerName();
        // It can be set. 
        Task SetName(string Name);

        [Transaction(TransactionOption.Required)]
        Task Deposit(int amount);

        [Transaction(TransactionOption.Required)]
        Task<bool> TryWithdraw(int amount);
    }
}
