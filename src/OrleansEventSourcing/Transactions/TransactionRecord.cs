using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{


   /// <summary>
   /// Record that is kept for each transaction at each participant
   /// </summary>
   /// <typeparam name="TOperation"></typeparam>
    internal class TransactionRecord<TOperation> : List<TOperation>  
    {
        public TransactionRecord() : base(1) { } // common case is single operation

        #region execution phase

        public Guid Id;  

        public List<TOperation> Events;
        public DateTime Priority;
        public DateTime Deadline;
        public DateTime Timestamp;

        public IEnumerable<TOperation> Reads => this; // inherited to save an object allocation
        public IEnumerable<TOperation> Writes => Events ?? Enumerable.Empty<TOperation>();


        public int NumberReads => this.Count;
        public int NumberWrites => Events == null ? 0 : Events.Count;

        public void AddOperation(TOperation op, bool isRead)
        {
            if (isRead)
            {
                this.Add(op);
            } 
            else
            {
                if (Events == null) Events = new List<TOperation>(1);
                Events.Add(op);
            }
        }
   

        // for handling lock upgrades that are blocked by transactions already in the lock
        public bool IsBlocked;
        public List<LockUpgrade> Blocks;

        public struct LockUpgrade
        {
            public TransactionRecord<TOperation> Record;
            public TOperation Operation;
            public bool IsRead;
            public Task Task;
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

        // used for remote commit
        public DateTime? LastSent;                     
        public bool PrepareIsPersisted;
        public TaskCompletionSource<Status> ConfirmationResponsePromise;

        public int DepCount = NotYetInCommitStage; // either a dependency count, or a code indicating stage
        public const int InBatch = -1;
        public const int Done = -2;
        public const int NotYetInCommitStage = -3;
        public List<TransactionRecord<TOperation>> Deps;


        public bool ReadyToBatch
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
                         || (Events == null && LastSent.HasValue);  // this participant did not write and finished prepare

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
                        return Events == null;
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
                        return Events == null;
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
                    return $"LCE wc={WaitCount} rtb={ReadyToBatch}";

                case CommitRole.RemoteCommit:
                    return $"RCE pip={PrepareIsPersisted} ls={LastSent.HasValue} ro={IsReadOnly} rtb={ReadyToBatch}";

                default:
                    throw new NotImplementedException();
            }
        }

        #endregion
    }


}
