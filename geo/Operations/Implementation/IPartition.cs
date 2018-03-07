using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Operations.Implementation
{

    public interface IPartition : ICoordinator
    {
        Task<TResult> Read<TState,TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class, new();

        Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new();

        Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new();

        Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct;

        Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct;

        Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct;
    }


  

}
