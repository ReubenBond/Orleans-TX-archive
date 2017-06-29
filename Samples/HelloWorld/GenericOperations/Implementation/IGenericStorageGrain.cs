using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Operations.Implementation
{
   
    public interface IGenericStorageGrain<TState> : Orleans.IGrainWithStringKey
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);

    }
}
