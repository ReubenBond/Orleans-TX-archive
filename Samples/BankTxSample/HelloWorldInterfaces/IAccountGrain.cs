using System.Collections.Generic;
using System.Threading.Tasks;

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

        Task Deposit(int amount);

        Task<bool> TryWithdraw(int amount);
    }
}
