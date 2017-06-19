using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace HelloWorld.Interfaces
{
    /// <summary>
    /// Orleans grain communication interface that will save all greetings
    /// </summary>
    public interface IBankGrain : Orleans.IGrainWithIntegerKey
    {
        [Transaction(TransactionOption.Required)]
        Task<bool> TryTransfer(Guid fromAccount, Guid toAccount, int ammount);
    }
}
 