using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans;

namespace GeoBenchmarks.Operations.Implementation
{

    public interface IStorageGrain<TState>
    {
        Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings);

        Task Update(IUpdateOperation<TState> op, Settings settings);

        Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings);
    }
}
