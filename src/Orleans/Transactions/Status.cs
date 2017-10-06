using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.Transactions
{

    public enum Status
    {
        Ok,

        UserAbort,         // the transaction threw an exception

        PrepareTimeout,    // TM could not finish prepare in time
        CascadingAbort,    // a transaction this transaction depends on aborted
        BrokenLock,        // a lock was lost due to timeout, wait-die, or failures
        LockValidationFailed,  // during prepare, recorded accesses did not match

        StorageConflict,   // storage was modified by duplicate grain

        PresumedAbort,     // TM never heard of this transaction

        UnknownException,  // an unkown exception was caught
        AssertionFailed,   // an internal assertion was violated
    }

    public static class StatusExtensions
    {
        public static bool DefinitelyAborted(this Status status)
        {
            switch (status)
            {
                case Status.PrepareTimeout:
                case Status.CascadingAbort:
                case Status.BrokenLock:
                case Status.LockValidationFailed:
                case Status.UserAbort:                
                    return true;

                default:
                    return false;
            }
        }

    }

    

    /// <summary>
    /// Exception that is used internally for communicating transaction status back to the TA
    /// </summary>
    [Serializable]
    public class OrleansTransactionCommitException : Exception
    {
        public Status Status { get; private set; }

        public OrleansTransactionCommitException(Status status)  
        {
            Status = status;
        }
 
        public OrleansTransactionException ConvertToUserException(string TransactionId)
        {
            switch (Status)
            {
                case Status.PrepareTimeout:
                    return new OrleansTransactionPrepareTimeoutException(TransactionId);

                case Status.CascadingAbort:
                    return new OrleansCascadingAbortException(TransactionId);

                case Status.BrokenLock:
                    return new OrleansBrokenTransactionLockException(TransactionId, "before prepare");

                case Status.LockValidationFailed:
                    return new OrleansBrokenTransactionLockException(TransactionId, "when validating accesses during prepare");

                default:
                    return new OrleansTransactionInDoubtException(TransactionId, $"failure during transaction commit, status={Status}");
            }
        }

#if !NETSTANDARD
        public OrleansTransactionCommitException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            this.Status = (Status) info.GetUInt16(nameof(this.Status));
        }

        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue(nameof(this.Status), (ushort) this.Status);
        }
#endif
    }



}
