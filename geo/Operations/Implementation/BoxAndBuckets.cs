using Orleans.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [Serializable]
    public class ObjectBucket<TState> where TState : class, new()
    {
        public Dictionary<string, TState> Entries { get; set; } = new Dictionary<string, TState>();

        public TResult Apply<TResult>(IReadOperation<TState, TResult> op)
        {
            TState state;
            if (!Entries.TryGetValue(op.Key, out state))
            {
                state = new TState();
            }
            return op.Execute(state);
        }

        public void Apply(IUpdateOperation<TState> op)
        {
            TState state;
            if (!Entries.TryGetValue(op.Key, out state))
            {
                Entries.Add(op.Key, state = new TState());
            }
            op.Execute(state);
        }

        public TResult Apply<TResult>(IUpdateOperation<TState, TResult> op)
        {
            TState state;
            if (!Entries.TryGetValue(op.Key, out state))
            {
                Entries.Add(op.Key, state = new TState());
            }
            return op.Execute(state);
        }

        public TResult ApplyWithoutEffect<TResult>(IUpdateOperation<TState, TResult> op, SerializationManager sm)
        {
            TState state;
            if (!Entries.TryGetValue(op.Key, out state))
            {
                state = new TState();
            }
            else
            {
                state = (TState)sm.DeepCopy(state);
            }
            return op.Execute(state);
        }
    }

    [Serializable]
    public class ValueBucket<TState> where TState : struct
    {
        public Dictionary<string, TState> Entries { get; set; } = new Dictionary<string, TState>();

        public TResult Apply<TResult>(IReadValueOperation<TState, TResult> op)
        {
            TState state;
            Entries.TryGetValue(op.Key, out state);
            return op.Execute(state);
        }

        public void Apply(IUpdateValueOperation<TState> op)
        {
            TState state;
            Entries.TryGetValue(op.Key, out state);
            op.Execute(state, out var newState);
            Entries[op.Key] = newState;
        }

        public TResult Apply<TResult>(IUpdateValueOperation<TState, TResult> op)
        {
            TState state;
            Entries.TryGetValue(op.Key, out state);
            var result = op.Execute(state, out var newState);
            Entries[op.Key] = newState;
            return result;
        }

        public TResult ApplyWithoutEffect<TResult>(IUpdateValueOperation<TState, TResult> op, SerializationManager sm)
        {
            TState state;
            if (Entries.TryGetValue(op.Key, out state))
            {
                state = (TState)sm.DeepCopy(state);
            }
            return op.Execute(state, out var ignored);
        }
    }


    [Serializable]
    public class Box<TState> where TState : struct
    {
        public TState State { get; set; }

        public TResult Apply<TResult>(IReadValueOperation<TState, TResult> op)
        {
            return op.Execute(State);
        }

        public void Apply(IUpdateValueOperation<TState> op)
        {
            op.Execute(State, out var newState);
            State = newState;
        }

        public TResult Apply<TResult>(IUpdateValueOperation<TState, TResult> op)
        {
            var result = op.Execute(State, out var newState);
            State = newState;
            return result;
        }

        public TResult ApplyWithoutEffect<TResult>(IUpdateValueOperation<TState, TResult> op, SerializationManager sm)
        {
            TState state = (TState)sm.DeepCopy(State);
            return op.Execute(state, out var ignored);
        }
    }
}
