using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Api
{
    public interface IIncrementalStorage<TState,TEvent>
    {
        Task<KeyValuePair<int, TState>> Load();

        Task<bool> UpdateStorage(IReadOnlyList<TEvent> events, int expectedVersion);
    }

    public interface IIncrementalStorageProvider 
    {
        Task<IIncrementalStorage<TState,TEvent>> Initialize<TState, TEvent>(
            Grain grain, string stateName, Action<TState,TEvent> applicationFunction);

    }
}
