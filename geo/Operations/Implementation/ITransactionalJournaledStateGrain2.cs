using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface ITransactionalJournaledStateGrain2<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState>
    {

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);

    }

    public interface ITransactionalJournaledStateGrain2Bucket<TState> : Orleans.IGrainWithStringKey, IStorageGrain<TState>
    {

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task Update(IUpdateOperation<TState> op, Settings settings);

        [Transaction(TransactionOption.Required)]
        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);

    }
}
