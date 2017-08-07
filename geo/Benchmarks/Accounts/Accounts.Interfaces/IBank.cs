using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Accounts.Interfaces
{
   
    public interface IBankGrain : Orleans.IGrainWithIntegerKey
    {
        [Transaction(TransactionOption.Required)]
        Task<bool> TryTransferTransactional(Guid fromAccount, Guid toAccount, int ammount);

        [Transaction(TransactionOption.NotSupported)]
        Task<bool> TryTransferNonTransactional(Guid fromAccount, Guid toAccount, int ammount);

        [Transaction(TransactionOption.NotSupported)]
        Task SetBalance(Guid toAccount, int amount);

        [Transaction(TransactionOption.Required)]
        Task Deposit(Guid toAccount, int amount);

        [Transaction(TransactionOption.Required)]
        Task TransactionalSetBalance(Guid toAccount, int amount);
    }
}
