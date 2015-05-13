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

    public interface ITransactionalGrainState<T> : IGrainState
    {
        // The transactionId of the transaction that wrote the current value
        WriteVersion Version { get; set; }

        // The last known committed version
        long StableVersion { get; set; }

        // The transactionId of the last transaction prepared
        long LastPrepared { get; set; }

        // base64 Serialized Log record
        // NOTE: this is more friendly to the persistence framework. Ideally this should just be the log record
        // but seems like generics is giving it trouble.
        SortedDictionary<long, string> Logs { get; set; }

        T Value { get; set; }
    }

    /// <summary>
    /// Orleans Transactional grain implementation class.
    /// </summary>
    public abstract class TransactionalGrain<TGrainState> : Grain<ITransactionalGrainState<TGrainState>>, ITransactionalGrain  where TGrainState : new()
    {
        // For each transaction, the copy of the state it is currently acting upon.
        private Dictionary<long, TGrainState> TransactionCopy;

        // Prevent multiple concurrent writes to persistence store.
        // Note that the TransactionalGrain methods are always interleaved.
        private AsyncLock PersistenceLock;

        // Transaction Log.
        private SortedDictionary<long, LogRecord<TGrainState>> Log { get; set; }

        // These are used as optimizations to allow reading consistent values outside of the lock
        private long CachedLastPrepared;
        private long CachedLastStable;

        private ITransactionAgent TransactionAgent;

        new protected TGrainState State { get { return GetState(); } }

        protected TransactionalGrain()
        {
            TransactionCopy = new Dictionary<long, TGrainState>();
            PersistenceLock = new AsyncLock();
            Log = new SortedDictionary<long, LogRecord<TGrainState>>();
        }

        public override Task OnActivateAsync()
        {
            // Recovery.

            CachedLastPrepared = base.State.LastPrepared;
            CachedLastStable = base.State.StableVersion;
            TransactionAgent = Silo.CurrentSilo.LocalTransactionAgent;

            if (base.State.Version.TransactionId == 0)
            {
                base.State.Value = new TGrainState();
            }
            else
            {
                DeserializeLogs();
            }

            Debug.Assert(base.State.Version.TransactionId == base.State.LastPrepared);

            // Rollback any known aborted transactions
            Restore();

            return TaskDone.Done;
        }

        #region ITransactionalGrain
        /// <summary>
        /// Implementation of ITransactionalGrain Prepare method. See interface documentation for more details.
        /// </summary>
        public async Task<bool> Prepare(long transactionId, int writeCount)
        {
            if (!this.Log.ContainsKey(transactionId))
            {
                // transaction must have aborted
                return false;
            }

            if (this.Log[transactionId].Version.WriteCount != writeCount)
            {
                // some write is missing!
                return false;
            }

            this.TransactionCopy.Remove(transactionId);

            if (this.CachedLastPrepared >= transactionId)
            {
                // Logs already persisted, nothing to do here
                return true;
            }

            bool success = true;

            // Note that the checks above will need to be done again
            // after we aquire the lock because things could change in the meantime.
            using (await this.PersistenceLock.LockAsync())
            {
                try
                {
                    if (!this.Log.ContainsKey(transactionId))
                    {
                        // transaction must have aborted
                        return false;
                    }

                    if (this.Log[transactionId].Version.WriteCount != writeCount)
                    {
                        // some write is missing!
                        return false;
                    }

                    // check if we need to do a log write
                    if (base.State.LastPrepared >= transactionId)
                    {
                        // Logs already persisted, nothing to do here
                        return true;
                    }

                    SerializeLogs();

                    this.CachedLastPrepared = base.State.LastPrepared;

                    // For simplicity and (potentially) efficiency we write all the logs we have
                    // even though for correctness we just need logs for t and earlier unprepared
                    // transactions;
                    // TODO: verify that the bug where a snapshot is not taken right-away in WriteStateAsync is fixed.
                    base.State.LastPrepared = base.State.Version.TransactionId;
                    await base.State.WriteStateAsync();
                    this.CachedLastPrepared = base.State.LastPrepared;
                }
                catch (Exception)
                {
                    // Something wrong happened while writing logs
                    base.State.LastPrepared = this.CachedLastPrepared;
                    // TODO: Report the error somewhere for diagnostic purposes?
                    success = false;
                }
            }

            return success;
        }

        /// <summary>
        /// Implementation of ITransactionalGrain Abort method. See interface documentation for more details.
        /// </summary>
        public Task Abort(long transactionId)
        {
            // Rollback t if it has changed the grain
            if (this.Log.ContainsKey(transactionId))
            {
                Rollback(transactionId);
            }
            return TaskDone.Done;
        }

        /// <summary>
        /// Implementation of ITransactionalGrain Commit method. See interface documentation for more details.
        /// </summary>
        public async Task Commit(long transactionId)
        {
            // Learning that t is committed implies that all pending transactions before t also committed
            if (transactionId > this.CachedLastStable)
            {
                using (await this.PersistenceLock.LockAsync())
                {
                    if (transactionId <= base.State.StableVersion)
                    {
                        // Transaction commit already persisted.
                        return;
                    }

                    // Trim the logs to remove old versions. 
                    // Note that we try to keep the highest version that is below or equal to the ReadOnlyTransactionId
                    // so that we can use it to serve read only transactions.
                    long highestKey = transactionId;
                    foreach (var key in this.Log.Keys)
                    {
                        if (key > this.TransactionAgent.ReadOnlyTransactionId)
                        {
                            break;
                        }

                        highestKey = key;
                    }

                    while (this.Log.Count > 0 && this.Log.Keys.First() < highestKey)
                    {
                        long tId = this.Log.Keys.First();
                        this.Log.Remove(tId);
                    }

                    try
                    {
                        SerializeLogs();

                        this.CachedLastStable = base.State.StableVersion;
                        base.State.StableVersion = transactionId;

                        // While we're at it let's prepare transactions as well.
                        this.CachedLastPrepared = base.State.LastPrepared;
                        base.State.LastPrepared = base.State.Version.TransactionId;

                        await base.State.WriteStateAsync();


                        this.CachedLastStable = base.State.StableVersion;
                        this.CachedLastPrepared = base.State.LastPrepared;
                    }
                    catch (Exception)
                    {
                        base.State.StableVersion = this.CachedLastStable;
                        base.State.LastPrepared = this.CachedLastPrepared;

                        throw;
                    }
                }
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
            var thisRef = TransactionalGrainFactory.Cast(this.AsReference());

            if (this.TransactionCopy.ContainsKey(info.TransactionId))
            {
                return this.TransactionCopy[info.TransactionId];
            }

            // Find the appropriate version of the state to serve for this transaction.
            // We enforce reads in transaction id order, hence we find the version written by the highest 
            // transaction less than or equal to this one
            var readState = base.State.Value;
            var readVersion = base.State.Version;
            bool versionAvailable = base.State.Version.TransactionId <= info.TransactionId;

            foreach (var key in this.Log.Keys)
            {
                if (key > info.TransactionId)
                {
                    break;
                }

                versionAvailable = true;
                readState = this.Log[key].NewVal;
                readVersion = this.Log[key].Version;
            }

            if (!versionAvailable)
            {
                // This can only happen if old versions are gone due to checkpointing.
                throw new OrleansTransactionVersionDeletedException(info.TransactionId);
            }

            if (info.IsReadOnly)
            {
                // Sanity check to make sure this is indeed a stable version.
                Debug.Assert(readVersion.TransactionId <= this.CachedLastStable);
            }

            if (readVersion.TransactionId == info.TransactionId)
            {
                // Just reading our own write here.
                // Sanity check to see if there's a lost write.
                if (info.WriteSet.ContainsKey(thisRef) && info.WriteSet[thisRef] > readVersion.WriteCount)
                {
                    // Context has record of more writes than we have, some writes must be lost.
                    throw new OrleansTransactionAbortedException(info.TransactionId, "Lost Write");
                }
            }
            else
            {
                if (info.ReadSet.ContainsKey(thisRef) && info.ReadSet[thisRef] != readVersion)
                {
                    // Uh-oh. Read two different versions of the grain.
                    throw new OrleansValidationFailedException(info.TransactionId);
                }

                info.ReadSet[thisRef] = readVersion;

                if (readVersion.TransactionId != info.TransactionId && readVersion.TransactionId > base.State.StableVersion)
                {
                    info.DependentTransactions.Add(readVersion.TransactionId);
                }
            }

            var copy = (TGrainState)SerializationManager.DeepCopy(readState);

            if (!info.IsReadOnly)
            {
                this.TransactionCopy[info.TransactionId] = copy;
            }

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

            var value = this.TransactionCopy[info.TransactionId];
            ITransactionalGrain thisRef = TransactionalGrainFactory.Cast(this.AsReference());
            
            //
            // Validation
            //

            if (base.State.Version.TransactionId > info.TransactionId)
            {
                // Prevent cycles. Wait-die
                throw new OrleansTransactionWaitDieException(info.TransactionId);
            }

            WriteVersion version;
            version.TransactionId = info.TransactionId;
            version.WriteCount = 1;
            if (base.State.Version.TransactionId == info.TransactionId)
            {
                version.WriteCount = base.State.Version.WriteCount + 1;
            }

            //
            // Update Transaction Context
            //
            if (!info.WriteSet.ContainsKey(thisRef))
            {
                info.WriteSet.Add(thisRef, 0);
            }
            info.WriteSet[thisRef]++;

            if (base.State.Version.TransactionId != info.TransactionId && base.State.Version.TransactionId > base.State.StableVersion)
            {
                info.DependentTransactions.Add(base.State.Version.TransactionId);
            }

            //
            // Modify the State
            //
            if (!this.Log.ContainsKey(info.TransactionId))
            {
                LogRecord<TGrainState> r = new LogRecord<TGrainState>();
                this.Log[info.TransactionId] = r;
            }

            this.Log[info.TransactionId].NewVal = value;
            this.Log[info.TransactionId].Version = version;
            base.State.Value = value;
            base.State.Version = version;

            this.TransactionCopy.Remove(info.TransactionId);
        }

        /// <summary>
        /// Undo writes to restore state to pre transaction value.
        /// </summary>
        private void Rollback(long transactionId)
        {
            while (this.Log.Count > 0 && this.Log.Keys.Last() >= transactionId)
            {
                long tId = this.Log.Keys.Last();
                LogRecord<TGrainState> log = this.Log[tId];

                this.Log.Remove(tId);


                this.TransactionCopy.Remove(tId);
            }

            if (this.Log.Count > 0)
            {
                base.State.Version = this.Log.Values.Last().Version;
                base.State.Value = this.Log.Values.Last().NewVal;
            }
            else
            {
                WriteVersion initialVersion;
                initialVersion.TransactionId = 0;
                initialVersion.WriteCount = 0;

                base.State.Version = initialVersion;
                base.State.Value = new TGrainState();
            }
        }

        /// <summary>
        /// Check with the transaction agent and rollback any aborted transaction.
        /// </summary>
        private void Restore()
        {
            foreach (var transactionId in this.Log.Keys)
            {
                if (transactionId > base.State.StableVersion && TransactionAgent.IsAborted(transactionId))
                {
                    Rollback(transactionId);
                    return;
                }
            }
        }

        /// <summary>
        /// Write log in the format needed for the persistence framework and copy to the persistent state interface.
        /// </summary>
        private void SerializeLogs()
        {
            base.State.Logs.Clear();
            foreach (var key in this.Log.Keys)
            {
                var record = this.Log[key];

                var sw = new BinaryTokenStreamWriter();
                SerializationManager.Serialize(record, sw);
                base.State.Logs[key] = System.Convert.ToBase64String((sw.ToByteArray()));
            }
        }

        /// <summary>
        /// Read Log from persistent state interface.
        /// </summary>
        private void DeserializeLogs()
        {
            this.Log.Clear();
            foreach (var key in base.State.Logs.Keys)
            {
                var bytes = System.Convert.FromBase64String(base.State.Logs[key]);
                var sr = new BinaryTokenStreamReader(bytes);
                this.Log[key] = SerializationManager.Deserialize<LogRecord<TGrainState>>(sr);
            }
        }

    }
}
