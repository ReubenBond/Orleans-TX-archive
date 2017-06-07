using Orleans.Runtime;
using System;
using System.Runtime.Serialization;

namespace Orleans.Transactions
{
    /// <summary>
    /// Base class for all transaction exceptions
    /// </summary>
    [Serializable]
    public class OrleansTransactionException : OrleansException
    {
        public OrleansTransactionException() : base("Orleans transaction error.") { }

        public OrleansTransactionException(string message) : base(message) { }

        public OrleansTransactionException(string message, Exception innerException) : base(message, innerException) { }
#if !NETSTANDARD
        protected OrleansTransactionException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the runtime was unable to start a transaction.
    /// </summary>
    [Serializable]
    public class OrleansStartTransactionFailedException : OrleansTransactionException
    {
        public OrleansStartTransactionFailedException(Exception innerException)
            : base("Failed to start transaction. Check InnerException for details", innerException)
        {
        }

#if !NETSTANDARD
        public OrleansStartTransactionFailedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the runtime is unable to determine whether a transaction
    /// has committed.
    /// </summary>
    [Serializable]
    public class OrleansTransactionInDoubtException : OrleansTransactionException
    {
        public TransactionId TransactionId { get; private set; }

        public OrleansTransactionInDoubtException(TransactionId transactionId) : base(string.Format("Transaction {0} is InDoubt", transactionId))
        {
            this.TransactionId = transactionId;
        }

#if !NETSTANDARD
        public OrleansTransactionInDoubtException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            this.TransactionId = this.TransactionId;
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(this.TransactionId), this.TransactionId);
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted.
    /// </summary>
    [Serializable]
    public class OrleansTransactionAbortedException : OrleansTransactionException
    {
        public TransactionId TransactionId { get; private set; }

        public OrleansTransactionAbortedException(TransactionId transactionId) : base(string.Format("Transaction {0} Aborted", transactionId)) 
        {
            this.TransactionId = transactionId;
        }

        public OrleansTransactionAbortedException(TransactionId transactionId, Exception innerException) : 
            base(string.Format("Transaction {0} Aborted because of an unhandled exception. See InnerException for details", transactionId), innerException)
        {
            this.TransactionId = transactionId;
        }

        public OrleansTransactionAbortedException(TransactionId transactionId, string msg) : base(msg) 
        {
            this.TransactionId = transactionId;
        }

#if !NETSTANDARD
        public OrleansTransactionAbortedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            this.TransactionId = this.TransactionId;
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(this.TransactionId), this.TransactionId);
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because of optimistic concurrency control validation failure.
    /// </summary>
    [Serializable]
    public class OrleansValidationFailedException : OrleansTransactionAbortedException
    {
        public OrleansValidationFailedException(TransactionId transactionId) : base(transactionId) 
        { 
        }

#if !NETSTANDARD
        public OrleansValidationFailedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because a dependent transaction aborted.
    /// </summary>
    [Serializable]
    public class OrleansCascadingAbortException : OrleansTransactionAbortedException
    {
        public TransactionId DependentTransactionId { get; private set; }

        public OrleansCascadingAbortException(TransactionId transactionId, TransactionId dependentId)
            : base(transactionId, string.Format("Transaction {0} aborted because its dependent transaction {1} aborted", transactionId, dependentId))
        {
            this.DependentTransactionId = dependentId;
        }

#if !NETSTANDARD
        public OrleansCascadingAbortException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            this.DependentTransactionId = this.DependentTransactionId;
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(this.DependentTransactionId), this.DependentTransactionId);
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because a method did not await all its pending calls.
    /// </summary>
    [Serializable]
    public class OrleansOrphanCallException : OrleansTransactionAbortedException
    {
        public OrleansOrphanCallException(TransactionId transactionId, int pendingCalls)
            : base(
                transactionId,
                $"Transaction {transactionId} aborted because method did not await all its outstanding calls ({pendingCalls})")
        {
        }

#if !NETSTANDARD
        public OrleansOrphanCallException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because some of its participant grains did not prepare successfully.
    /// </summary>
    [Serializable]
    public class OrleansPrepareFailedException : OrleansTransactionAbortedException
    {
        public OrleansPrepareFailedException(TransactionId transactionId)
            : base(transactionId, string.Format("Transaction {0} aborted because Prepare phase did not succeed", transactionId))
        {
        }

#if !NETSTANDARD
        public OrleansPrepareFailedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because it did not complete within timeout period.
    /// </summary>
    [Serializable]
    public class OrleansTransactionTimeoutException : OrleansTransactionAbortedException
    {
        public OrleansTransactionTimeoutException(TransactionId transactionId)
            : base(transactionId, string.Format("Transaction {0} aborted because it exceeded timeout period", transactionId))
        {
        }

#if !NETSTANDARD
        public OrleansTransactionTimeoutException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing transaction has aborted because it attempted to read or override a grain written by a transaction with higher Id.
    /// </summary>
    [Serializable]
    public class OrleansTransactionWaitDieException : OrleansTransactionAbortedException
    {
        public OrleansTransactionWaitDieException(TransactionId transactionId)
            : base(transactionId, string.Format("Transaction {0} aborted because of Wait-Die cycle prevention", transactionId))
        {
        }

#if !NETSTANDARD
        public OrleansTransactionWaitDieException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the executing read-only transaction has aborted because it attempted to write to a grain.
    /// </summary>
    [Serializable]
    public class OrleansReadOnlyViolatedException : OrleansTransactionAbortedException
    {
        public OrleansReadOnlyViolatedException(TransactionId transactionId)
            : base(transactionId, string.Format("Transaction {0} aborted because it attempted to write a grain", transactionId))
        {
        }

#if !NETSTANDARD
        public OrleansReadOnlyViolatedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the transaction aborted because the grain version required has been deleted.
    /// </summary>
    [Serializable]
    public class OrleansTransactionVersionDeletedException : OrleansTransactionAbortedException
    {
        public OrleansTransactionVersionDeletedException(TransactionId transactionId)
            : base(
                transactionId,
                string.Format(
                    "Transaction {0} aborted because it required reading an old version of a grain that is no longer available",
                    transactionId))
        {
        }

#if !NETSTANDARD
        public OrleansTransactionVersionDeletedException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    /// <summary>
    /// Signifies that the transaction references a version of the state that is not yet stable.
    /// </summary>
    [Serializable]
    public class OrleansTransactionUnstableVersionException : OrleansTransactionAbortedException
    {
        public OrleansTransactionUnstableVersionException(TransactionId transactionId)
            : base(transactionId, $"Transaction {transactionId} references not yet stable data.")
        {
        }

#if !NETSTANDARD
        public OrleansTransactionUnstableVersionException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

    [Serializable]
    public class OrleansTransactionServiceNotAvailableException : OrleansTransactionException
    {
        public OrleansTransactionServiceNotAvailableException() : base("Transaction service not available")
        {
        }

#if !NETSTANDARD
        public OrleansTransactionServiceNotAvailableException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }
}
