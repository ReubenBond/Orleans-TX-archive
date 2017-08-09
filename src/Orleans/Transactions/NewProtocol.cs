
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Orleans.Transactions
{
    /// <summary>
    /// Interface that allows a component to take part in transaction orchestration.
    /// </summary>

    #region participant interface

    /// <summary>
    /// Notification that execution phase did not complete successfully, and prepare will not be called.
    /// </summary>
    /// <remarks>
    /// For two-phase locking, this releases locks held during the execution phase.
    /// </remarks>
    [Serializable]
    [Immutable]
    public class AbortRequest
    {
        /// <summary>
        /// Guid of the aborted transaction
        /// </summary>
        public Guid TransactionId;

        /// <summary>
        /// timestamp of the aborted transaction, if it has one
        /// (timestamp is determined at beginning of prepare phase only)
        /// </summary>
        public DateTime? TimeStamp;

        public override string ToString()
        {
            return $"AbortRequest({TransactionId})";
        }
    }


    /// <summary>
    /// First phase of the 2-phase commit. To succeed the resource
    /// must have all the writes that were part of the transaction and is able
    /// to persist these writes to persistent storage.
    /// </summary>
    /// <remarks>
    /// The resource cannot abort the transaction after it has returned true from
    /// Prepare.  However, if it can infer that the transaction will definitely
    /// be aborted (e.g., because it learns that the transaction depends on another
    /// transaction which has aborted) then it can proceed to rollback the aborted
    /// transaction.
    /// </remarks>
    [Serializable]
    [Immutable]
    public class PrepareRequest
    {
        /// <summary>
        /// the Guid of the transaction to prepare
        /// </summary>
        public Guid TransactionId;

        public bool ShouldUseEarlyLockRelease;

        /// <summary>
        /// number of reads/writes performed to this resource by this transaction
        /// </summary>
        public AccessCounter AccessCount;

        /// <summary>
        /// a timestamp for this transaction
        /// </summary>
        public DateTime TimeStamp;

        /// <summary>
        /// the transaction manager for this transaction
        /// </summary>
        public ITransactionalResource TransactionManager;

        public override string ToString()
        {
            return $"PrepareRequest({TransactionId},{AccessCount.Reads},{AccessCount.Writes},{TimeStamp})";
        }
    }


    /// <summary>
    /// Notification that a previously prepared transaction was aborted.
    /// </summary>
    [Serializable]
    [Immutable]
    public class CancelRequest
    {
        /// <summary>
        /// timestamp of the aborted transaction
        /// </summary>
        public DateTime TimeStamp;

        public override string ToString()
        {
            return $"CancelRequest({TimeStamp})";
        }
    }

    /// <summary>
    /// Notification that a previously prepared transaction was committed.
    /// </summary>
    /// <remarks>
    /// If this method returns without throwing an exception the TM is
    /// allowed to forget about the transaction. This means that the resource
    /// must durably remember that this transaction committed so that it does
    /// not query for its status.
    /// </remarks>        
    [Serializable]
    [Immutable]
    public class ConfirmRequest
    {
        /// <summary>
        /// timestamp of the committed transaction
        /// </summary>
        public DateTime TimeStamp;

        public Guid TransactionId;

        public override string ToString()
        {
            return $"ConfirmRequest({TimeStamp})";
        }
    }

    #endregion

    #region TM interface

    /// <summary>
    /// Persists a commit record, and thereby commits the transaction.
    /// </summary>
    [Serializable]
    [Immutable]
    public class CommitRequest
    {
        /// <summary>
        /// timestamp of the transaction to commit
        /// </summary>
        public DateTime TimeStamp;

        public Guid TransactionId;

        /// <summary>
        /// list of participants of the transaction
        /// </summary>
        public List<ITransactionalResource> Participants = new List<ITransactionalResource>();

        public override string ToString()
        {
            var p = string.Join(",", Participants.Select(x => x.ToShortString()));
            return $"CommitRequest({TimeStamp},{p})";
        }
    }

    /// <summary>
    /// Pings the TM to let it know we are waiting for a notification
    /// </summary>
    [Serializable]
    [Immutable]
    public class PingRequest
    {
        /// <summary>
        /// timestamp of the transaction to check
        /// </summary>
        public DateTime TimeStamp;

        public override string ToString()
        {
            return $"PingRequest({TimeStamp})";
        }
    }

    /// <summary>
    /// The TM can respond with an aborted status
    /// </summary>
    [Serializable]
    public enum PingResponse
    {
        None,
        IsAborted
    }


    #endregion
}