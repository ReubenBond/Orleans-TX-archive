using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface ITransactionalJournaledStateGrain2<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }

    public interface ITransactionalJournaledStateGrain2Bucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState> where TState : class
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings);

    }

    
    public interface IValueTransactionalJournaledStateGrain2<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }
    

    
    public interface IValueTransactionalJournaledStateGrain2Bucket<TState> : Orleans.IGrainWithStringKey, IValueStorageGrain<TState> where TState : struct
    {

        [Transaction(TransactionOption.Required)]
        Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateValueOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings);

    }
    
}
