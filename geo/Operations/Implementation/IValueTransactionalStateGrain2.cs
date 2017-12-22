using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface IValueTransactionalStateGrain2<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }

    public interface IValueTransactionalStateGrain2Bucket<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }
}
