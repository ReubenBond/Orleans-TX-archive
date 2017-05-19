using Orleans.Concurrency;
using Orleans.Runtime;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    /// <summary>
    /// The lower-layer state. Contains both a stable checkpoint and a log of active transactions.
    /// </summary>
    [Serializable]
    public class StorageModel<TState, TEvent, TVersion>
         where TState : class, new()
         where TEvent : class
         where TVersion: struct, IComparable<TVersion>
    {
        public TState StableState { get; set; } = new TState();

        public TVersion StableVersion { get; set; }

        public SortedDictionary<TVersion, TEvent> TentativeChanges { get; set; } 
            = new SortedDictionary<TVersion, TEvent>();

        public TVersion HighestRead { get; set; }

        public TVersion HighestVersionWritten {
            get {
                return TentativeChanges.Count > 0 ? TentativeChanges.Last().Key : StableVersion;
            }
        }


        #region transactional state events

        /// <summary>
        /// All events that update the transactional storage model must implement this
        /// </summary>
        public interface IEvent {
            void Apply(StorageModel<TState, TEvent, TVersion> state, Action<TState, TEvent> ApplicationFunction);
        }

        [Serializable]
        [Immutable]
        public class PrepareEvent : IEvent
        {
            public TVersion Version { get; set; }

            public TEvent Event { get; set; }

            public void Apply(StorageModel<TState, TEvent, TVersion> state, Action<TState, TEvent> ApplicationFunction)
            {
                state.TentativeChanges[Version] = Event;
            }
        }

        [Serializable]
        [Immutable]
        public class CancelledEvent : IEvent
        {
            public TVersion Version { get; set; }

            public void Apply(StorageModel<TState, TEvent, TVersion> state, Action<TState, TEvent> ApplicationFunction)
            {
                state.TentativeChanges.Remove(Version);  
            }
        }

        [Serializable]
        [Immutable]
        public class ConfirmedEvent : IEvent
        {
            public TVersion Version { get; set; }

            public void Apply(StorageModel<TState, TEvent, TVersion> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (Version.CompareTo(state.StableVersion) > 0)
                {
                    // remove the event from TentativeChanges
                    var change = state.TentativeChanges[Version];
                    state.TentativeChanges.Remove(Version);

                    // apply it to stable state
                    ApplicationFunction(state.StableState, change);
                    state.StableVersion = Version;
                }
            }
        }

        [Serializable]
        [Immutable]
        public class ReadEvent : IEvent
        {
            public TVersion ReadingTransaction { get; set; }

            public void Apply(StorageModel<TState, TEvent, TVersion> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (ReadingTransaction.CompareTo(state.HighestRead) > 0)
                    state.HighestRead = ReadingTransaction;
            }
        }

        #endregion

        public override string ToString()
        {
            return string.Join("",
                $"stable={StableVersion}",
                $" tentative=[{string.Join(",", TentativeChanges.Keys)}]",
                $" highestRead={HighestRead}"
            );
        }
    }
}
