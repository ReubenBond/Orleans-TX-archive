using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Generic
{
  
    public interface IGenericTxStorageGrain<TState> : Orleans.IGrainWithStringKey
    {

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Read<TReturn>(StorageReadOperation<TState, TReturn> op);

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Update<TReturn>(StorageUpdateOperation<TState, TReturn> op);

    }
}
