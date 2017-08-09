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
    public class StorageModel2<TState, TEvent>
         where TState : class, new()
         where TEvent : class
    {
        public TState StableState { get; set; } = new TState();

        public DateTime StableVersion { get; set; }

        public DateTime LastPrepared { get; set; }

        public DateTime CommitLowerBound { get; set; }

        public List<PrepareEvent> PrepareRecords { get; set; }
            = new List<PrepareEvent>();

        public List<CommitEvent> CommitRecords { get; set; }
            = new List<CommitEvent>();


        public PrepareEvent LastPreparedWrite
        {
            get
            {
                if (PrepareRecords.Count == 0)
                {
                    return null;
                }
                else
                {
                    return PrepareRecords[PrepareRecords.Count - 1];
                }
            }
        }

        public DateTime TentativeVersion
        {
            get
            {
                var x = LastPreparedWrite;
                return x?.TimeStamp ?? StableVersion;
            }
        }

        #region transactional state events

        /// <summary>
        /// All events that update the transactional storage model must implement this
        /// </summary>
        public interface IEvent
        {
            void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction);
        }

        [Serializable]
        [Immutable]
        public class PrepareEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public List<TEvent> Events { get; set; }

            public ITransactionalResource TransactionManager { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                // we are keeping preparation records in storage only if the transaction did at least one write
                if (Events.Count > 0)
                {
                    state.PrepareRecords.Add(this);
                }

                if (state.LastPrepared < TimeStamp)
                    state.LastPrepared = TimeStamp;
            }
        }

        [Serializable]
        [Immutable]
        public class ReadPrepareEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (state.LastPrepared < TimeStamp)
                    state.LastPrepared = TimeStamp;
            }
        }

        [Serializable]
        [Immutable]
        public class CancelledEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.PrepareRecords.FindIndex(pe => pe.TimeStamp == TimeStamp);
                if (pos != -1)
                    state.PrepareRecords.RemoveAt(pos);
            }
        }

        [Serializable]
        [Immutable]
        public class ConfirmedEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (state.PrepareRecords.Count == 0
                    || state.PrepareRecords[0].TimeStamp != TimeStamp)
                {
                    return; // must have already been confirmed.  
                }

                var record = state.PrepareRecords[0];
                state.PrepareRecords.RemoveAt(0);

                // apply changes to stable state
                foreach (var change in record.Events)
                    ApplicationFunction(state.StableState, change);

                state.StableVersion = record.TimeStamp;
            }
        }

        [Serializable]
        [Immutable]
        public class CommitEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public Guid TransactionId { get; set; }

            public List<ITransactionalResource> Participants { get; set; } = new List<ITransactionalResource>();

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                state.CommitRecords.Add(this);
            }
        }

        [Serializable]
        [Immutable]
        public class RaiseCommitLowerBoundEvent : IEvent
        {
            public DateTime CommitLowerBound { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                state.CommitLowerBound = CommitLowerBound;
            }
        }

        [Serializable]
        [Immutable]
        public class CollectEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.CommitRecords.FindIndex(pe => pe.TimeStamp == TimeStamp);
                if (pos != -1)
                    state.CommitRecords.RemoveAt(pos);
            }
        }

        #endregion

        public override string ToString()
        {
            return string.Join("",
                $" prepared=[{string.Join(",", PrepareRecords.Select(e => e.TimeStamp))}]",
                $" committed=[{string.Join(",", CommitRecords.Select(e => e.TimeStamp))}]"
                );
        }
    }
}
