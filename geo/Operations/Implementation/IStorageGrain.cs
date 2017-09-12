using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface IStorageGrain<TState> where TState : class
    {
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        Task Update(IUpdateOperation<TState> op, Settings settings);

        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);
    }

    
    public interface IValueStorageGrain<TState> where TState : struct
    {
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);
    }
    
}
