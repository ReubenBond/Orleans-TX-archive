using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface IStateGrain<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }

    
    public interface IValueStateGrain<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }
    
    public interface IStateGrainBucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }
    
    public interface IValueStateGrainBucket<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }
    
}
