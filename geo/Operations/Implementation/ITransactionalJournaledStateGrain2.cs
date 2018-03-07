using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace Operations.Implementation
{
    public interface ITransactionalJournaledStateGrain2 : ICoordinator, IPartition
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TState, TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.Required)]
        Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new();

        [Transaction(TransactionOption.Required)]
        Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct;

        [Transaction(TransactionOption.Required)]
        Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct;

        [Transaction(TransactionOption.Required)]
        Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct;

       

    }


}
