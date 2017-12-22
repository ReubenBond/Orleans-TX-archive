using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface ITransactionalStateGrain2<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }

    public interface ITransactionalStateGrain2Bucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }
}
