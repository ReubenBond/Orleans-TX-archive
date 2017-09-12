using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface ITransactionalJournaledStateGrain<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState: class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }

    public interface ITransactionalJournaledStateGrainBucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }
}
