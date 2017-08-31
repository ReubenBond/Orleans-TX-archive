using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface IStateGrain<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState>
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);

    }

    public interface IStateGrainBucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState>
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);

    }
}
