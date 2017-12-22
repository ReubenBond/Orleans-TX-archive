using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{ 
    // record kept for each executing transaction
    internal class TransactionRecord2<TState>
    {
        public TransactionRecord2()
        {
        }

        #region execution phase

        public Guid Id;

        public DateTime Priority;
        public DateTime Deadline;
        public DateTime Timestamp;

        public int NumberReads;
        public int NumberWrites;

        public TState State;
        public long SequenceNumber;

        public void AddRead()
        {
            NumberReads++;
        }
        public void AddWrite()
        {
            NumberWrites++;
        }

        #endregion

        #region commit phase

        public CommitRole Role;

        // used for readonly and local commit
        public TaskCompletionSource<bool> PromiseForTA;

        // used for local and remote commit
        public ITransactionalResource TransactionManager;

        // used for local commit
        public List<ITransactionalResource> WriteParticipants;
        public int WaitCount;
        public DateTime WaitingSince;
        public DateTime? LastConfirmationAttempt;

        // used for remote commit
        public DateTime? LastSent;
        public bool PrepareIsPersisted;
        public TaskCompletionSource<Status> ConfirmationResponsePromise;

        public bool ReadyToCommit
        {
            get
            {
                switch (Role)
                {
                    case CommitRole.ReadOnly:
                        return true;

                    case CommitRole.LocalCommit:
                        return WaitCount == 0; // received all "Prepared" messages

                    case CommitRole.RemoteCommit:
                        return
                            (ConfirmationResponsePromise != null)  // TM has sent confirm and is waiting for response
                         || (NumberWrites == 0 && LastSent.HasValue);  // this participant did not write and finished prepare

                    default:
                        throw new NotImplementedException();
                }
            }
        }

        public bool IsReadOnly
        {
            get
            {
                switch (Role)
                {
                    case CommitRole.ReadOnly:
                        return true;
                    case CommitRole.LocalCommit:
                        return false;
                    case CommitRole.RemoteCommit:
                        return NumberWrites == 0;
                    default:
                        throw new NotImplementedException();
                }
            }
        }

        public bool Batchable
        {
            get
            {
                switch (Role)
                {
                    case CommitRole.ReadOnly:
                    case CommitRole.LocalCommit:
                        return true;
                    case CommitRole.RemoteCommit:
                        return NumberWrites == 0;
                    default:
                        throw new NotImplementedException();
                }
            }
        }

        // formatted for debugging commit queue contents
        public override string ToString()
        {
            switch (Role)
            {
                case CommitRole.NotYetDetermined:
                    return $"ND";

                case CommitRole.ReadOnly:
                    return $"RE";

                case CommitRole.LocalCommit:
                    return $"LCE wc={WaitCount} rtb={ReadyToCommit}";

                case CommitRole.RemoteCommit:
                    return $"RCE pip={PrepareIsPersisted} ls={LastSent.HasValue} ro={IsReadOnly} rtb={ReadyToCommit}";

                default:
                    throw new NotImplementedException();
            }
        }

        #endregion
    }


}
