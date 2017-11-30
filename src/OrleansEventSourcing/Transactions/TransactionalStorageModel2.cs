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
    {
        public TState StableState { get; set; } = new TState();

        public DateTime TimeStamp { get; set; }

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
            public Guid TransactionId { get; set; }

            public DateTime TimeStamp { get; set; }

            public List<TEvent> Events { get; set; }

            public ITransactionalResource TransactionManager { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (state.TimeStamp < TimeStamp)
                    state.TimeStamp = TimeStamp;

                // we are keeping preparation records in storage only if the transaction did at least one write
                if (Events.Count > 0)
                {
                    state.PrepareRecords.Add(this);
                }
            }
        }

        [Serializable]
        [Immutable]
        public class ReadEvent : IEvent
        {
            public DateTime TimeStamp { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (state.TimeStamp < TimeStamp)
                    state.TimeStamp = TimeStamp;
            }
        }

        [Serializable]
        [Immutable]
        public class CancelledEvent : IEvent
        {
            public Guid TransactionId { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.PrepareRecords.FindIndex(pe => pe.TransactionId == TransactionId);
                if (pos != -1)
                    state.PrepareRecords.RemoveAt(pos);
            }
        }

        [Serializable]
        [Immutable]
        public class ConfirmedEvent : IEvent
        {
            public Guid TransactionId { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.PrepareRecords.FindIndex(pe => pe.TransactionId == TransactionId);
                if (pos != -1)
                {
                    var record = state.PrepareRecords[pos];

                    state.PrepareRecords.RemoveAt(pos);

                    // apply changes to stable state
                    foreach (var change in record.Events)
                        ApplicationFunction(state.StableState, change);
                }
            }
        }

        [Serializable]
        [Immutable]
        public class CommitEvent : IEvent
        {
            public Guid TransactionId { get; set; }

            public DateTime TimeStamp { get; set; }

            public List<ITransactionalResource> WriteParticipants { get; set; } = new List<ITransactionalResource>();

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                state.CommitRecords.Add(this);
            }
        }


        [Serializable]
        [Immutable]
        public class CollectEvent : IEvent
        {
            public Guid TransactionId { get; set; }

            public void Apply(StorageModel2<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.CommitRecords.FindIndex(pe => pe.TransactionId == TransactionId);
                if (pos != -1)
                    state.CommitRecords.RemoveAt(pos);
            }
        }

        #endregion

        public override string ToString()
        {
            return string.Join("",
                $" prepared=[{string.Join(",", PrepareRecords.Select(e => e.TransactionId))}]",
                $" committed=[{string.Join(",", CommitRecords.Select(e => e.TransactionId))}]"
                );
        }
    }
}
