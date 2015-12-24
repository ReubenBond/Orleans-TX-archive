using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Text;
using Orleans;
using Orleans.Serialization;
using System.Diagnostics;
using System.Threading;
using Orleans.Runtime;

namespace Orleans.Transactions
{

    public class TransactionalGrainState<T> : GrainState
    {
        public List<Tuple<long, T>> ActiveVersions { get; set; }

        public SortedDictionary<long, Tuple<long, T>> StableVersions { get; set; }
    }

    /// <summary>
    /// Orleans Transactional grain implementation class.
    /// </summary>
    public abstract class TransactionalGrain<TGrainState> : Grain<TransactionalGrainState<TGrainState>>, ITransactionalGrain where TGrainState : new()
    {
        new protected TGrainState State { get { return GetState(); } }

        private ITransactionAgent transactionAgent;

        // For each transaction, the copy of the state it is currently acting upon.
        private Dictionary<long, TGrainState> transactionCopy;

        // Access to base.State must always be protected by this lock.
        // Prevent multiple concurrent writes to persistence store.
        // Note that the TransactionalGrain methods are always interleaved.
        private AsyncLock persistenceLock;

        // In-memory version of the persistent state.
        private SortedDictionary<long, LogRecord<TGrainState>> stableVersions;
        private List<LogRecord<TGrainState>> activeVersions;

        private long lockOwner;
        private TGrainState activeState;
        private int writeCount;

        protected TransactionalGrain()
        {
            transactionCopy = new Dictionary<long, TGrainState>();
            persistenceLock = new AsyncLock();
            stableVersions = new SortedDictionary<long, LogRecord<TGrainState>>();
            activeVersions = new List<LogRecord<TGrainState>>();
            lockOwner = 0;
            writeCount = 0;
        }

        public override Task OnActivateAsync()
        {
            this.transactionAgent = Silo.CurrentSilo.LocalTransactionAgent;

            Recovery();

            return TaskDone.Done;
        }

        #region ITransactionalGrain
        /// <summary>
        /// Implementation of ITransactionalGrain Prepare method. See interface documentation for more details.
        /// </summary>
        public async Task<bool> Prepare(long transactionId, int writeCount, long? readVersion)
        {
            if (this.transactionCopy.ContainsKey(transactionId))
            {
                this.transactionCopy.Remove(transactionId);
            }

            if (this.lockOwner != transactionId || this.writeCount != writeCount)
            {
                return false;
            }

            long previousVersion;
            GetLatestVersion(out previousVersion);
            if (readVersion != null && readVersion != previousVersion)
            {
                return false;
            }

            if (writeCount == 0)
            {
                // This transaction did not write this grain, no need to persist anything.
                ReleaseGrainLock();
                return true;
            }

            var record = new LogRecord<TGrainState>();
            record.NewVal = activeState;
            record.Version = transactionId;
            this.activeVersions.Add(record);
            ReleaseGrainLock();

            bool success = true;
            using (await this.persistenceLock.LockAsync())
            {
                try
                {
                    foreach (var l in base.State.ActiveVersions)
                    {
                        if (l.Item1 == transactionId)
                        {
                            // transaction is already prepared, no need to do anything
                            return true;
                        }
                    }

                    // For simplicity and (potentially) efficiency we write everyting we have even
                    // though for correctness, to prepare a transaction T we just need logs for T and 
                    // earlier unprepared transactions
                    await Persist();
                }
                catch (Exception)
                {
                    success = false;
                }
            }

            if (!success)
            {
                await Abort(transactionId);
            }

            return success;
        }

        /// <summary>
        /// Implementation of ITransactionalGrain Abort method. See interface documentation for more details.
        /// </summary>
        public Task Abort(long transactionId)
        {
            // Rollback t if it has changed the grain
            Rollback(transactionId);
            return TaskDone.Done;
        }

        /// <summary>
        /// Implementation of ITransactionalGrain Commit method. See interface documentation for more details.
        /// </summary>
        public async Task Commit(List<long> transactionId, List<long> timestamp)
        {
            using (await this.persistenceLock.LockAsync())
            {
                if (base.State.StableVersions.ContainsKey(timestamp.Last()))
                {
                    Debug.Assert(base.State.StableVersions[timestamp.Last()].Item1 == transactionId.Last());
                    // Transaction commit already persisted.
                    return;
                }

                bool foundOverlap = false;
                int knownCommittedCount = 0;
                for (int i = 0; i < transactionId.Count; i++)
                {
                    Debug.Assert(knownCommittedCount < this.activeVersions.Count);
                    if (transactionId[i] == this.activeVersions[knownCommittedCount].Version)
                    {
                        foundOverlap = true;
                        this.stableVersions[timestamp[i]] = this.activeVersions[knownCommittedCount];
                    }
                    else
                    {
                        Debug.Assert(!foundOverlap);
                    }

                    if (foundOverlap)
                    {
                        knownCommittedCount++;
                    }
                }

                if (!foundOverlap)
                {
                    // Transaction commit already persisted.
                    return;
                }

                this.activeVersions.RemoveRange(0, knownCommittedCount);

                await Persist();
            }
        }

        #endregion

        /// <summary>
        /// Transactional Read procedure.
        /// </summary>
        private TGrainState GetState()
        {
            Restore();

            var info = TransactionContext.GetTransactionInfo();
            var thisRef = TransactionalGrainFactory.Cast(this.AsReference<ITransactionalGrain>());

            if (info.IsReadOnly)
            {
                long stamp = -1;
                foreach (var key in this.stableVersions.Keys)
                {
                    if (key > info.Timestamp)
                    {
                        break;
                    }

                    stamp = key;
                }

                if (stamp == -1)
                {
                    // This can only happen if old versions are gone due to checkpointing.
                    throw new OrleansTransactionVersionDeletedException(info.Timestamp);
                }

                return (TGrainState)SerializationManager.DeepCopy(this.stableVersions[stamp].NewVal);
            }

            CheckLock(info);

            if (this.transactionCopy.ContainsKey(info.TransactionId))
            {
                return this.transactionCopy[info.TransactionId];
            }

            TGrainState readState = default(TGrainState);
            long readVersion = 0;
            bool stable = true;

            if (writeCount != 0)
            {
                // Just reading our own write
                readState = this.activeState;
            }
            else
            {
                GetLatest(out readState, out readVersion, out stable);

                info.ReadSet[thisRef] = readVersion;

                if (!stable)
                {
                    info.DependentTransactions.Add(readVersion);
                }
            }

            var copy = (TGrainState)SerializationManager.DeepCopy(readState);

            this.transactionCopy[info.TransactionId] = copy;


            return copy;
        }

        /// <summary>
        /// Transactional Write procedure.
        /// </summary>
        protected void SaveState()
        {
            var info = TransactionContext.GetTransactionInfo();
            if (info.IsReadOnly)
            {
                // For obvious reasons...
                throw new OrleansReadOnlyViolatedException(info.TransactionId);
            }

            Restore();

            var value = this.transactionCopy[info.TransactionId];
            ITransactionalGrain thisRef = TransactionalGrainFactory.Cast(this.AsReference<ITransactionalGrain>());

            CheckLock(info);

            writeCount++;

            //
            // Update Transaction Context
            //
            if (!info.WriteSet.ContainsKey(thisRef))
            {
                info.WriteSet.Add(thisRef, 0);
            }
            info.WriteSet[thisRef]++;

            if (this.activeVersions.Count > 0 && this.activeVersions.Last().Version != info.TransactionId)
            {
                info.DependentTransactions.Add(this.activeVersions.Last().Version);
            }

            //
            // Modify the State
            //
            this.activeState = value;

            this.transactionCopy.Remove(info.TransactionId);
        }

        /// <summary>
        /// Undo writes to restore state to pre transaction value.
        /// </summary>
        private void Rollback(long transactionId)
        {
            int idx = -1;
            for (int i = 0; i < this.activeVersions.Count; i++)
            {
                if (this.activeVersions[i].Version == transactionId)
                {
                    idx = i;
                }

                if (idx != -1)
                {
                    var tId = this.activeVersions[i].Version;
                    this.transactionCopy.Remove(tId);
                }
            }

            if (idx != -1)
            {
                this.activeVersions.RemoveRange(idx, this.activeVersions.Count - idx);

                // If there is a lock owner, it must be aborted as well.
                transactionId = lockOwner;
            }

            if (transactionId == lockOwner)
            {
                ReleaseGrainLock();
            }
        }

        /// <summary>
        /// Check with the transaction agent and rollback any aborted transaction.
        /// </summary>
        private void Restore()
        {
            foreach (var record in this.activeVersions)
            {
                var transactionId = record.Version;
                if (transactionAgent.IsAborted(transactionId))
                {
                    Rollback(transactionId);
                    return;
                }
            }

            if (this.lockOwner != 0 && transactionAgent.IsAborted(this.lockOwner))
            {
                Rollback(this.lockOwner);
                return;
            }
        }

        /// <summary>
        /// Write log in the format needed for the persistence framework and copy to the persistent state interface.
        /// </summary>
        private void SerializeLogs()
        {
            base.State.StableVersions.Clear();
            base.State.ActiveVersions.Clear();

            foreach (var key in this.stableVersions.Keys)
            {
                var record = this.stableVersions[key];
                base.State.StableVersions[key] = Tuple.Create(record.Version, record.NewVal);
            }

            foreach (var log in this.activeVersions)
            {
                base.State.ActiveVersions.Add(Tuple.Create(log.Version, log.NewVal));
            }
        }

        /// <summary>
        /// Read Log from persistent state interface.
        /// </summary>
        private void DeserializeLogs()
        {
            this.stableVersions.Clear();
            this.activeVersions.Clear();

            foreach (var key in base.State.StableVersions.Keys)
            {
                LogRecord<TGrainState> record = new LogRecord<TGrainState>();
                record.NewVal = base.State.StableVersions[key].Item2;
                record.Version = base.State.StableVersions[key].Item1;

                this.stableVersions[key] = record;
            }

            foreach (var rec in base.State.ActiveVersions)
            {
                LogRecord<TGrainState> record = new LogRecord<TGrainState>();
                record.NewVal = rec.Item2;
                record.Version = rec.Item1;
                this.activeVersions.Add(record);
            }
        }

        private async Task Persist()
        {
            Exception error = null;

            // Trim the logs to remove old versions. 
            // Note that we try to keep the highest version that is below or equal to the ReadOnlyTransactionId
            // so that we can use it to serve read only transactions.
            long oldestVersionToKeep = 0;
            foreach (var key in this.stableVersions.Keys)
            {
                if (key > this.transactionAgent.ReadOnlyTransactionId)
                {
                    break;
                }

                oldestVersionToKeep = key;
            }

            while (this.stableVersions.Keys.First() < oldestVersionToKeep)
            {
                long tId = this.stableVersions.Keys.First();
                this.stableVersions.Remove(tId);
            }

            try
            {
                SerializeLogs();
                await base.WriteStateAsync();
            }
            catch (Exception e)
            {
                error = e;
                // TODO: Log the error here to capture original stack trace
            }

            if (error != null)
            {
                // TODO: what happens if we also get an exception here? state is not guaranteed to be in sync with storage.
                await base.ReadStateAsync();
                Recovery();
                throw error;
            }
        }

        private void Recovery()
        {
            if (base.State.StableVersions == null)
            {
                base.State.StableVersions = new SortedDictionary<long, Tuple<long, TGrainState>>();
                base.State.ActiveVersions = new List<Tuple<long, TGrainState>>();
            }

            if (base.State.StableVersions.Count == 0)
            {
                base.State.StableVersions[0] = Tuple.Create(0L, new TGrainState());
            }

            DeserializeLogs();

            // Rollback any known aborted transactions
            Restore();
        }

        private void CheckLock(TransactionInfo info)
        {
            var thisRef = TransactionalGrainFactory.Cast(this.AsReference<ITransactionalGrain>());
            if (this.lockOwner != info.TransactionId)
            {
                if (info.ReadSet.ContainsKey(thisRef) || info.WriteSet.ContainsKey(thisRef))
                {
                    // Uh-oh, lost the lock (Could be due to Wound-Wait or grain failure)
                    throw new OrleansTransactionLockLostException(info.TransactionId);
                }

                if (this.lockOwner > info.TransactionId)
                {
                    // Wound
                    Rollback(this.lockOwner);
                }

                if (this.lockOwner == 0)
                {
                    this.lockOwner = info.TransactionId;
                }
                else
                {
                    // Ideally, we should wait on the lock here.
                    // But since this check can't be async, we just abort the transaction.
                    // This should not be a big deal in practice, since grains are usually non-reentrant.
                    throw new OrleansTransactionAbortedException(info.TransactionId, "Grain lock already held");
                }
            }
        }

        private void GetLatest(out TGrainState readState, out long readVersion, out bool stable)
        {
            if (this.activeVersions.Count > 0)
            {
                readState = this.activeVersions.Last().NewVal;
                readVersion = this.activeVersions.Last().Version;
                stable = false;
            }
            else
            {
                var key = this.stableVersions.Keys.Last();
                readState = this.stableVersions[key].NewVal;
                readVersion = this.stableVersions[key].Version;
                stable = true;
            }
        }

        private void GetLatestVersion(out long readVersion)
        {
            TGrainState readState;
            bool stable;
            GetLatest(out readState, out readVersion, out stable);
        }

        private void ReleaseGrainLock()
        {
            lockOwner = 0;
            writeCount = 0;
        }

    }
}
