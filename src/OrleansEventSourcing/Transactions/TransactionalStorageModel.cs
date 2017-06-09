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
    public class StorageModel<TState, TEvent>
         where TState : class, new()
         where TEvent : class
    {
        public TState StableState { get; set; } = new TState();

        public TransactionalResourceVersion StableVersion { get; set; }

        public DateTime StableTimestamp { get; set; }

        public DateTime LastPrepared { get; set; }

        public List<PrepareEvent> PreparationRecords { get; set; }
            = new List<PrepareEvent>();

 
        public PrepareEvent LastPreparedWrite
        {
            get
            {
                if (PreparationRecords.Count == 0)
                {
                    return null;
                }
                else
                {
                    return PreparationRecords[PreparationRecords.Count - 1];
                }
            }
        }

        public TransactionalResourceVersion TentativeVersion
        {
            get
            {
                var x = LastPreparedWrite;
                return (x != null) ? 
                    TransactionalResourceVersion.Create(x.TransactionId, x.Events.Count) 
                    : StableVersion;
            }
        }

        public DateTime TentativeTimestamp
        {
            get
            {
                var x = LastPreparedWrite;
                return (x != null) ?  x.Timestamp : StableTimestamp;
            }
        }

        #region transactional state events

        /// <summary>
        /// All events that update the transactional storage model must implement this
        /// </summary>
        public interface IEvent {
            void Apply(StorageModel<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction);
        }

        [Serializable]
        [Immutable]
        public class PrepareEvent : IEvent
        {
            public long TransactionId { get; set; }

            public List<TEvent> Events { get; set; } = new List<TEvent>();

            public DateTime Timestamp { get; set; }

            public void Apply(StorageModel<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                // we are keeping preparation records in storage only if the transaction did at least one write
                if (Events.Count > 0)
                {
                    state.PreparationRecords.Add(this);
                }

                if (state.LastPrepared < Timestamp)
                    state.LastPrepared = Timestamp;
            }
        }

        [Serializable]
        [Immutable]
        public class CancelledEvent : IEvent
        {
            public long TransactionId { get; set; }

            public void Apply(StorageModel<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                var pos = state.PreparationRecords.FindIndex(pe => pe.TransactionId == TransactionId);
                if (pos != -1)
                    state.PreparationRecords.RemoveAt(pos); 
            }
        }

        [Serializable]
        [Immutable]
        public class ConfirmedEvent : IEvent
        {
            public long TransactionId { get; set; }

            public void Apply(StorageModel<TState, TEvent> state, Action<TState, TEvent> ApplicationFunction)
            {
                if (state.PreparationRecords.Count == 0 
                    || state.PreparationRecords[0].TransactionId != TransactionId)
                {
                    return; // must have already been confirmed.  
                }

                var record = state.PreparationRecords[0];
                state.PreparationRecords.RemoveAt(0);

                // apply changes to stable state
                foreach (var change in record.Events)
                    ApplicationFunction(state.StableState, change);

                state.StableTimestamp = record.Timestamp;

                state.StableVersion = TransactionalResourceVersion.Create(record.TransactionId, record.Events.Count);
            }
        }
 

        #endregion

        public override string ToString()
        {
            return string.Join("",
                $" tentative=[{string.Join(",", PreparationRecords.Select(e => e.TransactionId))}]"
            );
        }
    }
}
