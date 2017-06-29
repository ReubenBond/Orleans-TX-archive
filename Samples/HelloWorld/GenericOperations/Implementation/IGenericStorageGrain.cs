using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Operations.Implementation
{
   
    public interface IGenericStorageGrain<TState> : Orleans.IGrainWithStringKey
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Read<TReturn>(StorageReadOperation<TState, TReturn> op);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Update<TReturn>(StorageUpdateOperation<TState, TReturn> op);

    }
}
