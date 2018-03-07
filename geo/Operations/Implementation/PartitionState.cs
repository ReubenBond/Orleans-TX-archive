using Orleans.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    [Serializable]
    public class PartitionState
    {
        public Dictionary<string, object> Entries { get; set; } = new Dictionary<string, object>();

        public TResult Apply<TState, TResult>(IReadOperation<TState, TResult> op) where TState:class, new()
        {
            TState state;
            if (Entries.TryGetValue(op.Key, out var found))
            {
                state = (TState)found;
            }
            else
            {
                state = new TState();
            }
            return op.Execute(state);
        }

        public void Apply<TState>(IUpdateOperation<TState> op) where TState : class, new()
        {
            TState state;
            if (Entries.TryGetValue(op.Key, out var found))
            {
                state = (TState)found;
            }
            else
            {
                Entries.Add(op.Key, state = new TState());
            }
            op.Execute(state);
        }

        public TResult Apply<TState, TResult>(IUpdateOperation<TState, TResult> op) where TState : class, new()
        {
            TState state;
            if (Entries.TryGetValue(op.Key, out var found))
            {
                state = (TState)found;
            }
            else
            {
                Entries.Add(op.Key, state = new TState());
            }
            return op.Execute(state);
        }

        public TResult Apply<TState, TResult>(IReadValueOperation<TState, TResult> op) where TState : struct
        {
            if (Entries.TryGetValue(op.Key, out var found))
            {
                return op.Execute((TState)found);
            }
            else
            {
                return op.Execute(default(TState));
            }
        }

        public void Apply<TState>(IUpdateValueOperation<TState> op) where TState : struct
        {
            if (Entries.TryGetValue(op.Key, out var found))
            {
                op.Execute((TState)found, out var newstate);
                Entries[op.Key] = newstate;
            }
            else
            {
                op.Execute(default(TState), out var newstate);
                Entries[op.Key] = newstate;
            }
        }

        public TResult Apply<TState, TResult>(IUpdateValueOperation<TState, TResult> op) where TState : struct
        {
            TResult result;
            if (Entries.TryGetValue(op.Key, out var found))
            {
                result = op.Execute((TState)found, out var newstate);
                Entries[op.Key] = newstate;
            }
            else
            {
                result = op.Execute(default(TState), out var newstate);
                Entries[op.Key] = newstate;
            }
            return result;
        }
    }
}
