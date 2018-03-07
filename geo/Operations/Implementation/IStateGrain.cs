using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Operations.Implementation
{    
    public interface IStateGrain : ICoordinator, IPartition  
    {

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Read<TState, TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.NotSupported)]
        Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct;

        [Transaction(TransactionOption.NotSupported)]
        Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct;

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct;

    }



}
