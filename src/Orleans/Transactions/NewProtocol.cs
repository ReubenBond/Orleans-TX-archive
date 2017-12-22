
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
        public Guid TransactionId { get; set; }

        public override string ToString()
        {
            return $"AbortRequest({TransactionId})";
        }
    }


    /// <summary>
    /// Sent by TA to all participants except TM.  
    /// </summary>
    [Serializable]
    [Immutable]
    public class PrepareRequest
    {
        /// <summary>
        /// the Guid of the transaction to prepare
        /// </summary>
        public Guid TransactionId { get; set; }

        /// <summary>
        /// number of reads/writes performed to this resource by this transaction
        /// </summary>
        public AccessCounter AccessCount { get; set; }

        /// <summary>
        /// a timestamp for this transaction
        /// </summary>
        public DateTime TimeStamp { get; set; }

        /// <summary>
        /// the transaction manager for this transaction
        /// </summary>
        public ITransactionalResource TransactionManager { get; set; }

        public override string ToString()
        {
            return $"PrepareRequest({TransactionId},{AccessCount.Reads},{AccessCount.Writes},{TimeStamp:o},{TransactionManager?.ToShortString()})";
        }
    }

    /// <summary>
    /// Sent by TA to TM.  
    /// </summary>
    [Serializable]
    [Immutable]
    public class CommitRequest : PrepareRequest
    {
        /// <summary>
        /// list of participants of the transaction
        /// </summary>
        public List<ITransactionalResource> WriteParticipants { get; set; }

        public int TotalParticipants { get; set; }

        public override string ToString()
        {
            var p = string.Join(",", WriteParticipants.Select(x => x.ToShortString()));
            return $"CommitRequest({TransactionId},{AccessCount.Reads},{AccessCount.Writes},{TimeStamp:o},{TotalParticipants},{p})";
        }
    }


    /// <summary>
    /// Notification that a previously prepared transaction was aborted.
    /// </summary>
    [Serializable]
    [Immutable]
    public class CancelMessage
    {
        /// <summary>
        /// Guid of the aborted transaction
        /// </summary>
        public Guid TransactionId { get; set; }

        /// <summary>
        /// timestamp of the aborted transaction
        /// </summary>
        public DateTime TimeStamp { get; set; }

        /// <summary>
        /// Reason for abort
        /// </summary>
        public Status Status { get; set; }

        public override string ToString()
        {
            return $"CancelMessage({TransactionId},{Status})";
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
        /// Guid of the committed transaction
        /// </summary>
        public Guid TransactionId { get; set; }

        /// <summary>
        /// timestamp of the committed transaction
        /// </summary>
        public DateTime TimeStamp { get; set; }

        public override string ToString()
        {
            return $"ConfirmRequest({TransactionId})";
        }
    }

    #endregion

    #region TM interface


    /// <summary>
    /// lets the TM know that this participant has finished prepare
    /// </summary>
    [Serializable]
    [Immutable]
    public class PreparedMessage
    {
        /// <summary>
        /// Guid of the transaction to commit
        /// </summary>
        public Guid TransactionId { get; set; }

        /// <summary>
        /// timestamp of the transaction to commit
        /// </summary>
        public DateTime TimeStamp { get; set; }

        /// <summary>
        /// the participant that has finished the prepare
        /// </summary>
        public ITransactionalResource Participant { get; set; }

        /// <summary>
        /// Whether the prepare succeeded
        /// </summary>
        public Status Status { get; set; }

        public override string ToString()
        {
            return $"PreparedMessage({TransactionId},{Participant.ToShortString()},{Status})";
        }
    }

  

    /// <summary>
    /// lets the TM know that this participant is still waiting for a notification (confirm or cancel)
    /// </summary>
    [Serializable]
    [Immutable]
    public class PingMessage
    {
        /// <summary>
        /// Guid of the transaction
        /// </summary>
        public Guid TransactionId { get; set; }

        /// <summary>
        /// timestamp of the transaction
        /// </summary>
        public DateTime TimeStamp { get; set; }

        /// <summary>
        /// the participant that sent this ping
        /// </summary>
        public ITransactionalResource Participant { get; set; }

        public override string ToString()
        {
            return $"PingMessage({TransactionId},{Participant.ToShortString()})";
        }
    }



    #endregion
}