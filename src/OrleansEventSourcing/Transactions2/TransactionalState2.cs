using Orleans.LogConsistency;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orleans.Storage;
using Orleans.Transactions;
using Orleans.Runtime;
using Orleans.Facet;
using Orleans.Providers;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Runtime.LogConsistency;
using Newtonsoft.Json;
using System.Threading;
using System.Diagnostics;
using System.Text;
using Orleans.Serialization;
using Orleans.Runtime.Configuration;
using Orleans.Concurrency;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with transactional state
    /// <typeparam name="TState">The type of the state</typeparam>
    /// </summary>
    public partial class TransactionalState2<TState> :
          ITransactionalState2<TState>,
          ITransactionalResource,
          IConfigurableTransactionalState,
          IGrainBinder

        where TState : class, new()
    {
        private readonly IServiceProvider serviceProvider;
        private readonly SerializationManager serializationManager;

        private TransactionalStateConfiguration config;
        private ITransactionalResource transactionalResource;
        private Logger logger;
        private string logIdentity;


        //private TimeSpan DebuggerAllowance = Debugger.IsAttached ? TimeSpan.FromMinutes(5) : TimeSpan.FromTicks(0);
        private TimeSpan DebuggerAllowance = TimeSpan.FromTicks(0);

        // max time the TM will wait for prepare phase to complete
        private TimeSpan PrepareTimeout => TimeSpan.FromSeconds(20) + DebuggerAllowance;

        // max time a group can occupy the lock
        private TimeSpan LockTimeout => TimeSpan.FromSeconds(8) + DebuggerAllowance;

        // max time a transaction will wait for the lock to become available
        private TimeSpan LockAcquireTimeout => TimeSpan.FromSeconds(10) + DebuggerAllowance;


        private TimeSpan RemoteTransactionPingFrequency => TimeSpan.FromSeconds(60);
        private static TimeSpan ConfirmationRetryDelay => TimeSpan.FromSeconds(30);
        private static int ConfirmationRetryLimit => 3;


        private TState stableState;
        private long stableSequenceNumber;

        // the queues handling the various stages
        private CommitQueue2<TState> commitQueue;
        private StorageBatch<TState> storageBatch;

        private Dictionary<Guid, TransactionRecord2<TState>> _confirmationTasks;
        private Dictionary<Guid, TransactionRecord2<TState>> confirmationTasks
        {
            get
            {
                if (_confirmationTasks == null)
                {
                    _confirmationTasks = new Dictionary<Guid, TransactionRecord2<TState>>();
                }
                return _confirmationTasks;
            }
        }
 
        private Status problemFlag;
        private int failCounter;

        // moves transactions into and out of the lock stage
        private BatchWorker lockWorker;

        // processes storage and post-storage queues, moves transactions out of the commit stage
        private BatchWorker storageWorker;

        // processes confirmation tasks
        private BatchWorker confirmationWorker;


        private DateTime clock;

        private ITransactionalStateStorage<TState> storage;


        // collection tasks
        private Dictionary<DateTime, PMessages> unprocessedPreparedMessages;
        private class PMessages
        {
            public int Count;
            public Status Status;
        }

        // clock read and merge
        private DateTime MergeAndReadClock(DateTime other)
        {
            return clock = new DateTime(Math.Max(Math.Max(clock.Ticks + 1, other.Ticks + 1), DateTime.UtcNow.Ticks));
        }
        private void MergeClock(DateTime other)
        {
            if (other > clock)
                clock = other;
        }

        /// <summary>
        /// Construct a TransactionalStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalState2(
            IServiceProvider serviceProvider,
            SerializationManager serializationManager,
            GlobalConfiguration config,
            IGrainFactory grainFactory
            )
        {
            this.serviceProvider = serviceProvider;
            this.serializationManager = serializationManager;
            lockWorker = new BatchWorkerFromDelegate(LockWork);
            storageWorker = new BatchWorkerFromDelegate(StorageWork);
            confirmationWorker = new BatchWorkerFromDelegate(ConfirmationWork);

            if (MetaData.SerializerSettings == null)
            {
                var serializerSettings = OrleansJsonSerializer.GetDefaultSerializerSettings(serializationManager, grainFactory);
                serializerSettings.TypeNameHandling = TypeNameHandling.Auto;
                serializerSettings.PreserveReferencesHandling = PreserveReferencesHandling.None;
                serializerSettings.Converters.Add(new TransactionalResourceJsonConverter(grainFactory));
                MetaData.SerializerSettings = serializerSettings;
            }
        }

        public void Configure(TransactionalStateConfiguration configuration)
        {
            config = configuration;
        }

        public void Configure(FacetConfiguration facetConfiguration)
        {
            Configure(new TransactionalStateConfiguration(facetConfiguration));
        }


        #region commit queue operations

        private async Task StorageWork()
        {
            logger.Verbose2($"{logIdentity} /StorageWork");

            try
            {
                if (problemFlag != Status.Ok)
                {
                    logger.Verbose($"{logIdentity} restoring state after status={problemFlag}");

                    await Restore();


                }
                else
                {
                    // count committable entries at the bottom of the commit queue
                    int committableEntries = 0;
                    while (committableEntries < commitQueue.Count && commitQueue[committableEntries].ReadyToCommit)
                    {
                        committableEntries++;
                    }

                    // process all committable entries, assembling a storage batch
                    if (committableEntries > 0)
                    {
                        // process all committable entries, adding storage events to the storage batch
                        CollectEventsForBatch(committableEntries);

                        if (logger.IsVerbose)
                        {
                            var r = commitQueue.Count > committableEntries ? commitQueue[committableEntries].ToString() : "";
                            logger.Verbose($"{logIdentity} batchcommit={committableEntries} leave={commitQueue.Count - committableEntries} {r}");
                        }
                    }
                    else
                    {
                        // send or re-send messages and detect timeouts
                        CheckProgressOfCommitQueue();
                    }

                    // store the current storage batch, if it is not empty
                    if (storageBatch.BatchSize > 0)
                    {
                        var thisBatch = storageBatch;
                        var nextBatch = new StorageBatch<TState>(thisBatch);

                        // get the next batch in place so it can be filled while we store the old one
                        storageBatch = nextBatch;

                        nextBatch.ETag = await thisBatch.Store(storage, config.StateName);

                        if (committableEntries > 0)
                        {
                            // update stable state
                            var lastCommittedEntry = commitQueue[committableEntries - 1];
                            stableState = lastCommittedEntry.State;
                            stableSequenceNumber = lastCommittedEntry.SequenceNumber;

                            // remove committed entries from commit queue
                            commitQueue.RemoveFromFront(committableEntries);
                        }

                        // run follow-up actions
                        thisBatch.RunFollowUpActions();

                        storageWorker.Notify(); // re-check for work
                    }
                }

                logger.Verbose2($"{logIdentity} \\StorageWork");

                return;
            }
            catch (InconsistentStateException e)
            {
                logger.Warn(888, $"{logIdentity} reload from storage triggered by e-tag mismatch {e}");

                problemFlag = Status.StorageConflict;
            }
            catch (Exception e)
            {
                logger.Warn(888, $"{logIdentity} exception in storageWorker", e);

                problemFlag = Status.UnknownException;
            }

            // after exceptions, we try again, but with limits
            if (++failCounter < 10)
            {
                await Task.Delay(100);

                // this restarts the worker, which sees the problem flag and recovers.
                storageWorker.Notify();
            }
            else
            {
                // bail out
                logger.Warn(999, $"{logIdentity} storageWorker is bailing out");
            }
        }

        private void CheckProgressOfCommitQueue()
        {
            if (commitQueue.Count > 0)
            {
                var bottom = commitQueue[0];
                var now = DateTime.UtcNow;

                switch (bottom.Role)
                {
                    case CommitRole.LocalCommit:
                        {
                            // check for timeout periodically
                            if (bottom.WaitingSince + PrepareTimeout <= now)
                            {
                                AbortCommits(Status.PrepareTimeout);
                                lockWorker.Notify();
                            }
                            else
                            {
                                storageWorker.Notify(bottom.WaitingSince + PrepareTimeout);
                                if (logger.IsVerbose2)
                                    logger.Verbose2($"{logIdentity} {commitQueue.Count} waiting on: LocalCommitEntry {bottom.Timestamp:o} WaitCount={bottom.WaitCount}");
                            }
                            break;
                        }

                    case CommitRole.RemoteCommit:
                        {
                            if (bottom.PrepareIsPersisted && !bottom.LastSent.HasValue)
                            {
                                // send PreparedMessage to remote TM
                                bottom.TransactionManager.HandleOneWay(new PreparedMessage()
                                {
                                    TransactionId = bottom.TransactionId,
                                    TimeStamp = bottom.Timestamp,
                                    Participant = transactionalResource,
                                    Status = Status.Ok
                                }).Ignore();
                                bottom.LastSent = now;

                                if (bottom.IsReadOnly)
                                {
                                    storageWorker.Notify(); // we are ready to batch now
                                }
                                else
                                {
                                    storageWorker.Notify(bottom.LastSent.Value + RemoteTransactionPingFrequency);
                                }
                            }
                            else if (!bottom.IsReadOnly && bottom.LastSent.HasValue)
                            {
                                // send ping messages periodically to reactivate crashed TMs

                                if (bottom.LastSent + RemoteTransactionPingFrequency <= now)
                                {
                                    bottom.TransactionManager.HandleOneWay(new PingMessage()
                                    {
                                        TransactionId = bottom.TransactionId,
                                        TimeStamp = bottom.Timestamp,
                                        Participant = transactionalResource
                                    }).Ignore();
                                    bottom.LastSent = now;
                                }
                                else
                                {
                                    storageWorker.Notify(bottom.LastSent.Value + RemoteTransactionPingFrequency);
                                }
                            }

                            if (logger.IsVerbose2)
                                logger.Verbose2($"{logIdentity} {commitQueue.Count} waiting on: RemoteCommitEntry {bottom.Timestamp:o} IsReadOnly={bottom.IsReadOnly} PrepareIsPersisted={bottom.PrepareIsPersisted} LastSent={bottom.LastSent}");

                            break;
                        }

                    default:
                        {
                            logger.Error(777, $"{logIdentity} internal error: impossible case");
                            throw new NotImplementedException();
                        }
                }
            }
        }

        private void CollectEventsForBatch(int batchsize)
        {
            // collect events for batch
            for (int i = 0; i < batchsize; i++)
            {
                var entry = commitQueue[i];

                switch (entry.Role)
                {
                    case CommitRole.LocalCommit:
                        {
                            storageBatch.Prepare(entry.SequenceNumber, entry.TransactionId, entry.Timestamp, entry.TransactionManager, entry.State);
                            storageBatch.Commit(entry.TransactionId, entry.Timestamp, entry.WriteParticipants);
                            storageBatch.Confirm(entry.SequenceNumber);
                           
                            // after store, send response back to TA
                            storageBatch.FollowUpAction(() =>
                            {
                                if (logger.IsVerbose2)
                                {
                                    logger.Verbose2($"{logIdentity} committed {entry.Timestamp:o}");
                                }
                                entry.PromiseForTA.TrySetResult(true);
                            });

                            if (entry.WriteParticipants.Count > 1)
                            {
                                // after committing, we need to run a task to confirm and collect
                                storageBatch.FollowUpAction(() =>
                                {
                                    confirmationTasks.Add(entry.TransactionId, entry);
                                    confirmationWorker.Notify();
                                });
                            }
                            else
                            {
                                // there are no remote write participants to notify, so we can finish it all in one shot
                                storageBatch.Collect(entry.TransactionId);
                            }
                            break;
                        }

                    case CommitRole.RemoteCommit:
                        {
                            if (entry.ConfirmationResponsePromise == null)
                            {
                                // this is a read-only participant that has sent
                                // its prepared message.
                                // So we are really done and need not store or do anything.
                            }
                            else
                            {
                                // we must confirm in storage, and then respond to TM so it can collect
                                storageBatch.Confirm(entry.SequenceNumber);
                                storageBatch.FollowUpAction(() =>
                                {
                                    entry.ConfirmationResponsePromise.TrySetResult(Status.Ok);
                                });
                            }

                            break;
                        }

                    case CommitRole.ReadOnly:
                        {
                            // we are a participant of a read-only transaction. Must store timestamp and then respond.
                            storageBatch.Read(entry.Timestamp);
                            storageBatch.FollowUpAction(() =>
                            {
                                entry.PromiseForTA.TrySetResult(true);
                            });

                            break;
                        }

                    default:
                        {
                            logger.Error(777, $"{logIdentity} internal error: impossible case");
                            throw new NotImplementedException();
                        }
                }
            }
        }

        private void GetMostRecentState(out TState state, out long sequenceNumber)
        {
            if (commitQueue.Count == 0)
            {
                state = stableState;
                sequenceNumber = stableSequenceNumber;
            }
            else
            {
                var record = commitQueue.Last;
                state = record.State;
                sequenceNumber = record.SequenceNumber;
            }
        }

        private void AbortCommits(Status status, int from = 0)
        {
            // emtpy the back of the commit queue, starting at specified position
            for (int i = from; i < commitQueue.Count; i++)
            {
                NotifyOfAbort(commitQueue[i], i == from ? status : Status.CascadingAbort);
            }
            commitQueue.RemoveFromBack(commitQueue.Count - from);

            AbortExecutingTransactions("due to cascading abort");
        }

        private void NotifyOfAbort(TransactionRecord2<TState> entry, Status status)
        {
            switch (entry.Role)
            {
                case CommitRole.NotYetDetermined:
                    {
                        // cannot notify anyone. TA will detect broken lock during prepare.
                        break;
                    }
                case CommitRole.RemoteCommit:
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} aborting RemoteCommitEntry {entry.Timestamp:o} status={status}");

                        if (entry.LastSent.HasValue)
                            return; // cannot abort anymore if we already sent prepare-ok message

                        entry.TransactionManager.HandleOneWay(new PreparedMessage()
                        {
                            TransactionId = entry.TransactionId,
                            TimeStamp = entry.Timestamp,
                            Participant = transactionalResource,
                            Status = status
                        });
                        break;
                    }
                case CommitRole.LocalCommit:
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} aborting LocalCommitEntry {entry.Timestamp:o} status={status}");

                        // reply to transaction agent
                        entry.PromiseForTA.TrySetException(new OrleansTransactionCommitException(status));

                        // tell remote participants
                        foreach (var p in entry.WriteParticipants)
                            if (p != transactionalResource)
                            {
                                p.HandleOneWay(new CancelMessage()
                                {
                                    TransactionId = entry.TransactionId,
                                    TimeStamp = entry.Timestamp,
                                    Status = status
                                });
                            }

                        break;
                    }
                case CommitRole.ReadOnly:
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} aborting ReadEntry {entry.Timestamp:o} status={status}");

                        // reply to transaction agent
                        entry.PromiseForTA.TrySetException(new OrleansTransactionCommitException(status));

                        break;
                    }
                default:
                    {
                        logger.Error(777, $"{logIdentity} internal error: impossible case");
                        throw new NotImplementedException();
                    }
            }
        }

        #endregion
        private int CountBatchableOperationsAtTopOfCommitQueue()
        {
            int count = 0;
            int pos = commitQueue.Count - 1;
            while (pos >= 0 && commitQueue[pos].Batchable)
            {
                pos--;
                count++;
            }
            return count;
        }

        #region user operations

        /// <inheritdoc/>
        public Task<TResult> PerformUpdate<TResult>(Func<TState,TResult> operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            return PerformUpdate<TResult>(operation, null);
        }

        /// <inheritdoc/>
        public Task PerformUpdate(Action<TState> operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            return PerformUpdate<int>(null, operation);
        }

        // to avoid code duplication, we call this with exactly one of update1, update2 non-null
        private Task<TResult> PerformUpdate<TResult>(Func<TState,TResult> update1, Action<TState> update2)
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartWrite {info}");

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.Id);
            }

            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            return EnterLock<TResult>(info.TransactionId, info.Priority, recordedaccesses, false,
                new Task<TResult>(() =>
                {
                    // check if we expired while waiting
                    if (!currentGroup.TryGetValue(info.TransactionId, out var record))
                    {
                        throw new OrleansTransactionLockAcquireTimeoutException(info.TransactionId.ToString());
                    }

                    // merge the current clock into the transaction time stamp
                    record.Timestamp = MergeAndReadClock(info.TimeStamp);

                    // link to the latest state
                    if (record.State == null)
                    {
                        GetMostRecentState(out record.State, out record.SequenceNumber);
                    }

                    // if this is the first write, make a deep copy of the state
                    if (record.NumberWrites == 0)
                    {
                        record.State = (TState)serializationManager.DeepCopy(record.State);
                        record.SequenceNumber++;
                    }

                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} update-lock write v{record.SequenceNumber} {record.TransactionId} {record.Timestamp:o}");

                    // record this write in the transaction info data structure
                    info.RecordWrite(transactionalResource, record.Timestamp);

                    // record this participant as a TM candidate
                    if (info.TMCandidate != transactionalResource)
                    {
                        int batchsize = CountBatchableOperationsAtTopOfCommitQueue();
                        if (info.TMCandidate == null || batchsize > info.TMBatchSize)
                        {
                            info.TMCandidate = transactionalResource;
                            info.TMBatchSize = batchsize;
                        }
                    }

                    // perform the write
                    TResult result = default(TResult);
                    try
                    {
                        if (update1 != null)
                        {
                            result = update1(record.State);
                        }
                        else if (update2 != null)
                        {
                            update2(record.State);
                        }
                        return result;
                    }
                    finally
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} EndWrite {info} {result} {record.State}");
                    }
                }
            ));
        }

              
        public string CurrentTransactionId => ((TransactionInfo2)TransactionContext.GetTransactionInfo()).Id;

        /// <summary>
        /// Read the current state.
        /// </summary>
        public Task<TResult> PerformRead<TResult>(Func<TState,TResult> operation)
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartRead {info}");

            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            // schedule read access to happen under the lock
            return EnterLock<TResult>(info.TransactionId, info.Priority, recordedaccesses, true,
                 new Task<TResult>(() =>
                 {
                     // check if our record is gone because we expired while waiting
                     if (!currentGroup.TryGetValue(info.TransactionId, out var record))
                     {
                         throw new OrleansTransactionLockAcquireTimeoutException(info.TransactionId.ToString());
                     }

                     // merge the current clock into the transaction time stamp
                     record.Timestamp = MergeAndReadClock(info.TimeStamp);

                     if (record.State == null)
                     {
                         GetMostRecentState(out record.State, out record.SequenceNumber);
                     }

                     if (logger.IsVerbose)
                         logger.Verbose($"{logIdentity} update-lock read v{record.SequenceNumber} {record.TransactionId} {record.Timestamp:o}");

                     // record this read in the transaction info data structure
                     info.RecordRead(transactionalResource, record.Timestamp);

                     // perform the read 
                     TResult result = default(TResult);
                     try
                     {
                         result = operation(record.State);
                     }
                     finally
                     {
                         if (logger.IsVerbose2)
                             logger.Verbose2($"{logIdentity} EndRead {info} {result} {record.State}");
                     }

                     return result;
                 }));
        }
        #endregion

        #region transaction management

        public Task HandleRpc(object call)
        {
            return (logger.IsVerbose2) ? LoggedDispatch(call) : Dispatch(call);
        }
        public Task HandleOneWay(object call)
        {
            return (logger.IsVerbose2) ? LoggedDispatch(call) : Dispatch(call);
        }
        public async Task LoggedDispatch(object call)
        {
            logger.Verbose2($"{logIdentity} Start{call}");
            try
            {
                await Dispatch(call);
                logger.Verbose2($"{logIdentity} End{call} ok");
            }
            catch (OrleansTransactionCommitException e)
            {
                logger.Verbose2($"{logIdentity} End{call} exception: {e.Status}");
                throw e;
            }
            catch (Exception e)
            {
                logger.Verbose2($"{logIdentity} End{call} exception: {e}");
                throw e;
            }
        }
        private Task Dispatch(object call)
        {
            // post-execution phase requests for participants
            if (call is AbortRequest r0)
            {
                Abort(r0);
                return Task.CompletedTask;
            }
            if (call is PrepareRequest r1)
            {
                return Prepare(r1);
            }

            // post-commit phase requests for participants
            else if (call is ConfirmRequest r2)
            {
                return Confirm(r2);
            }
            else if (call is CancelMessage r3)
            {
                Cancel(r3);
                return Task.CompletedTask;
            }

            // requests for TM
            else if (call is PreparedMessage r4)
            {
                Prepared(r4);
                return Task.CompletedTask;
            }
            else if (call is PingMessage r5)
            {
                Ping(r5);
                return Task.CompletedTask;
            }

            throw new InvalidOperationException();
        }



        /// <summary>
        /// called on activation, and when recovering from storage conflicts or other exceptions.
        /// </summary>
        private async Task Restore()
        {
            // start the load
            var loadtask = this.storage.Load(this.config.StateName);

            // abort active transactions, without waking up waiters just yet
            AbortExecutingTransactions("due to restore");

            // abort all entries in the commit queue
            foreach (var entry in commitQueue.Elements)
            {
                NotifyOfAbort(entry, problemFlag);
            }
            commitQueue.Clear();

            var loadresponse = await loadtask;

            storageBatch = new StorageBatch<TState>(loadresponse);

            stableState = loadresponse.CommittedState;
            stableSequenceNumber = storageBatch.MetaData.StableSequenceNumber;

            if (logger.IsVerbose)
                logger.Verbose($"{logIdentity} Load v{stableSequenceNumber} {loadresponse.PendingStates.Count}p {storageBatch.MetaData.CommitRecords.Count}c");

            // ensure clock is consistent with loaded state
            MergeClock(storageBatch.MetaData.TimeStamp);

            // resume prepared transactions (not TM)
            foreach (var pr in loadresponse.PendingStates.OrderBy(ps => ps.TimeStamp))
            {
                if (pr.TransactionManager != null)
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} recover two-phase-commit {pr.TransactionId}");

                    var tm = (pr.TransactionManager == null) ? null :
                        JsonConvert.DeserializeObject<ITransactionalResource>(pr.TransactionManager, MetaData.SerializerSettings);

                    commitQueue.Add(new TransactionRecord2<TState>()
                    {
                        Role = CommitRole.RemoteCommit,
                        TransactionId = Guid.Parse(pr.TransactionId),
                        Timestamp = pr.TimeStamp,
                        State = pr.State,
                        TransactionManager = tm,
                        PrepareIsPersisted = true,
                        LastSent = default(DateTime),
                        ConfirmationResponsePromise = null
                    });
                }
            }

            // resume committed transactions (on TM)
            foreach (var kvp in storageBatch.MetaData.CommitRecords)
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} recover commit confirmation {kvp.Key}");

                confirmationTasks.Add(kvp.Key, new TransactionRecord2<TState>()
                {
                    Role = CommitRole.LocalCommit,
                    TransactionId = kvp.Key,
                    Timestamp = kvp.Value.Timestamp,
                    WriteParticipants = kvp.Value.WriteParticipants
                });
            }

            // clear the problem flag
            problemFlag = Status.Ok;

            // check for work
            confirmationWorker.Notify();
            storageWorker.Notify();
            lockWorker.Notify();
        }

        /// <summary>
        /// called for transactions that do not enter prepare phase
        /// </summary>
        private void Abort(AbortRequest request)
        {
            // release the lock
            Rollback(request.TransactionId, "abort message from TA", false);

            lockWorker.Notify();
        }

        public Task Prepare(PrepareRequest request)
        {

            // validate the lock
            if (!ValidateLock(request, out var status, out var record))
            {
                DetermineCommitRole(record, request);

                NotifyOfAbort(record, status);
            }
            else
            {
                DetermineCommitRole(record, request);

                // merge timestamp into hybrid clock
                MergeClock(record.Timestamp);
            }

            lockWorker.Notify();

            // wait for promise, if TA expects a response
            return record.PromiseForTA?.Task ?? Task.CompletedTask;
        }

        private void DetermineCommitRole(TransactionRecord2<TState> record, PrepareRequest request)
        {
            record.Timestamp = request.TimeStamp;

            if (request.TransactionManager == null)
            {
                record.Role = CommitRole.ReadOnly;
                record.PromiseForTA = new TaskCompletionSource<bool>();
            }
            else if (request is CommitRequest crequest)
            {
                record.Role = CommitRole.LocalCommit; // we are the TM
                record.WaitCount = crequest.TotalParticipants - 1;
                record.WaitingSince = DateTime.UtcNow;
                record.WriteParticipants = crequest.WriteParticipants;
                record.PromiseForTA = new TaskCompletionSource<bool>();
            }
            else
            {
                record.Role = CommitRole.RemoteCommit; // we are not the TM
                record.TransactionManager = request.TransactionManager;
                record.LastSent = null;
                record.PrepareIsPersisted = false;
            }
        }

        private void EnqueueCommit(TransactionRecord2<TState> record)
        {
            try
            {
                if (logger.IsVerbose2)
                    logger.Verbose2($"{logIdentity} start two-phase-commit {record.TransactionId} {record.Timestamp:o}");

                commitQueue.Add(record);

                // additional actions for each commit type
                switch (record.Role)
                {
                    case CommitRole.ReadOnly:
                        {
                            // no extra actions needed
                            break;
                        }

                    case CommitRole.LocalCommit:
                        {
                            // process prepared messages received ahead of time
                            if (unprocessedPreparedMessages != null
                                && unprocessedPreparedMessages.TryGetValue(record.Timestamp, out var info))
                            {
                                if (info.Status == Status.Ok)
                                {
                                    record.WaitCount -= info.Count;
                                }
                                else
                                {
                                    AbortCommits(info.Status, commitQueue.Count - 1);

                                    lockWorker.Notify();
                                }
                                unprocessedPreparedMessages.Remove(record.Timestamp);
                            }
                            break;
                        }

                    case CommitRole.RemoteCommit:
                        {
                            // optimization: can immediately proceed if dependency is implied
                            bool behindRemoteEntryBySameTM =
                                commitQueue.Count >= 2
                                && commitQueue[commitQueue.Count - 2] is TransactionRecord2<TState> rce
                                && rce.Role == CommitRole.RemoteCommit
                                && rce.TransactionManager.Equals(record.TransactionManager);

                            if (record.NumberWrites > 0)
                            {
                                storageBatch.Prepare(record.SequenceNumber, record.TransactionId, record.Timestamp, record.TransactionManager, record.State);
                            }
                            else
                            {
                                storageBatch.Read(record.Timestamp);
                            }

                            storageBatch.FollowUpAction(() =>
                            {
                                if (logger.IsVerbose2)
                                {
                                    logger.Verbose2($"{logIdentity} prepared {record.TransactionId} {record.Timestamp:o}");
                                }

                                record.PrepareIsPersisted = true;

                                if (behindRemoteEntryBySameTM)
                                {
                                    // can send prepared message immediately after persisting prepare record
                                    record.TransactionManager.HandleOneWay(new PreparedMessage()
                                    {
                                        TransactionId = record.TransactionId,
                                        TimeStamp = record.Timestamp,
                                        Participant = transactionalResource,
                                        Status = Status.Ok
                                    });
                                    record.LastSent = DateTime.UtcNow;
                                }
                            });
                            break;
                        }

                    default:
                        {
                            throw new NotImplementedException();
                        }
                }
            }
            catch (Exception e)
            {
                logger.Error(666, $"{logIdentity} transaction abort due to internal error in {nameof(EnqueueCommit)}: ", e);
                NotifyOfAbort(record, Status.UnknownException);
            }
        }


        public void Prepared(PreparedMessage message)
        {
            var pos = commitQueue.Find(message.TransactionId, message.TimeStamp);

            if (pos != -1)
            {
                var localEntry = commitQueue[pos];

                if (localEntry.Role != CommitRole.LocalCommit)
                {
                    logger.Error(666, $"{logIdentity} transaction abort due to internal error in {nameof(Prepared)}: wrong commit type");
                    throw new NotImplementedException("wrong commit type");
                }

                if (message.Status == Status.Ok)
                {
                    localEntry.WaitCount--;

                    storageWorker.Notify();
                }
                else
                {
                    AbortCommits(message.Status, pos);

                    lockWorker.Notify();
                }
            }
            else
            {
                // this message has arrived ahead of the commit request - we need to remember it

                if (unprocessedPreparedMessages == null)
                    unprocessedPreparedMessages = new Dictionary<DateTime, PMessages>();

                PMessages info;
                if (!unprocessedPreparedMessages.TryGetValue(message.TimeStamp, out info))
                {
                    unprocessedPreparedMessages[message.TimeStamp] = info = new PMessages();
                }
                if (message.Status == Status.Ok)
                {
                    info.Count++;
                }
                else
                {
                    info.Status = message.Status;
                }

                // TODO fix memory leak if corresponding commit messages never arrive
            }
        }

        public async Task Confirm(ConfirmRequest request)
        {
            // find in queue
            var pos = commitQueue.Find(request.TransactionId, request.TimeStamp);

            if (pos == -1)
                return; // must have already been removed

            var remoteEntry = commitQueue[pos];

            if (remoteEntry.Role != CommitRole.RemoteCommit)
            {
                logger.Error(666, $"{logIdentity} internal error in {nameof(Prepared)}: wrong commit type");
                throw new NotImplementedException();
            }

            // setting this field makes this entry ready for batching

            remoteEntry.ConfirmationResponsePromise = new TaskCompletionSource<Status>();

            storageWorker.Notify();

            // now we wait for the batch to finish

            var result = await remoteEntry.ConfirmationResponsePromise.Task;

            //ExitLockAtEnd(request.TimeStamp);

            if (result != Status.Ok)
            {
                throw new OrleansException($"could not confirm: {result}");
            }
        }

        public void Cancel(CancelMessage request)
        {
            // find in queue
            var pos = commitQueue.Find(request.TransactionId, request.TimeStamp);

            if (pos == -1)
                return; // must have already been removed

            storageBatch.Cancel(commitQueue[pos].SequenceNumber);

            storageWorker.Notify();

            AbortCommits(request.Status, pos);

            lockWorker.Notify();
        }

        public void Ping(PingMessage message)
        {
            if (commitQueue.Find(message.TransactionId, message.TimeStamp) != -1)
            {
                // no need to take special action now - the transaction is still
                // in the commit queue and its status is not yet determined.
                // confirmation or cancellation will be sent after committing or aborting.

                storageWorker.Notify(); // just in case the worker fell asleep or something
                return;
            }

            if (confirmationTasks.TryGetValue(message.TransactionId, out var record))
            {
                // re-send now
                record.LastSent = null;
                confirmationWorker.Notify();
            }
            else
            {
                // we never heard of this transaction - so it must have aborted
                message.Participant.HandleOneWay(new CancelMessage()
                {
                    TransactionId = message.TransactionId,
                    TimeStamp = message.TimeStamp,
                    Status = Status.PresumedAbort,
                });
            }
        }
    
        private Task ConfirmationWork()
        {
            logger.Verbose2($"{logIdentity} /ConfirmationWork");

            var sendlist = confirmationTasks.Where(r => !r.Value.LastConfirmationAttempt.HasValue
              || r.Value.LastConfirmationAttempt + ConfirmationRetryDelay < DateTime.UtcNow).ToList();

            foreach(var kvp in sendlist)
            {
                ConfirmationTask(kvp.Value).Ignore();
            }

            logger.Verbose2($"{logIdentity} \\ConfirmationWork");

            return Task.CompletedTask;
        }

        private async Task ConfirmationTask(TransactionRecord2<TState> record)
        {
            try
            {            
                var tasks = new List<Task>();

                var request = new ConfirmRequest()
                {
                    TransactionId = record.TransactionId,
                    TimeStamp = record.Timestamp
                };

                foreach (var p in record.WriteParticipants)
                {
                    if (p != transactionalResource)
                    {
                        tasks.Add(p.HandleRpc(request));
                    }
                }

                await Task.WhenAll(tasks);

                confirmationTasks.Remove(record.TransactionId);

                // all prepare records have been removed from all participants. 
                // Now we can remove the commit record.
                storageBatch.Collect(record.TransactionId);

                storageWorker.Notify();
            }
            catch (Exception e)
            {
                // we are giving up for now.
                // if pinged or reloaded from storage, we'll try again.
                logger.Warn(333, $"{logIdentity} Could not notify/collect:", e);
            }
         }

        #endregion

        #region facet plumbing

        /// <summary>
        /// Bind facet to grain
        /// </summary>
        public async Task BindAsync(Grain grain)
        {
            // bind extension to grain
            IProviderRuntime runtime = serviceProvider.GetRequiredService<IProviderRuntime>();
            Tuple<TransactionalExtension, ITransactionalExtension> boundExtension = await runtime.BindExtension<TransactionalExtension, ITransactionalExtension>(() => new TransactionalExtension());
            boundExtension.Item1.Register(config.StateName, this);
            this.transactionalResource = boundExtension.Item2.AsTransactionalResource(config.StateName);

            var loggerFactory = serviceProvider.GetRequiredService<Factory<string, Logger>>();
            this.logger = loggerFactory(grain.GetType().Name).GetSubLogger(config.StateName);
            this.logIdentity = transactionalResource.ToShortString();

            if (logger.IsVerbose)
                logger.Verbose("{0} Bind {1} {2}", logIdentity, grain, config.StateName);

            // setup custom storage
            if (!string.IsNullOrWhiteSpace(this.config.StorageProviderName))
            {
                this.storage = serviceProvider.GetServiceByName<ITransactionalStateStorage<TState>>(
                        this.config.StorageProviderName);
                // if not found, try to get a factory for it
                if (this.storage == null)
                {
                    var customStorageFactory = serviceProvider.GetServiceByName<ICustomTransactionalStorageFactory>(
                        this.config.StorageProviderName);

                    if (customStorageFactory != null)
                    {
                        if (logger.IsVerbose)
                            logger.Verbose($"{logIdentity} using custom storage factory {this.config.StorageProviderName}");

                        this.storage = customStorageFactory.CreateState<TState>(logIdentity);
                    }
                }
                else
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} using custom storage {this.config.StorageProviderName}");
                }
            }
            if (this.storage == null)
            {
                throw new OrleansException("this implementation requires a custom storage provider");
            }

            await Restore();

            // kick off worker
            storageWorker.Notify();
        }

        public bool Equals(ITransactionalResource other)
        {
            return transactionalResource.Equals(other);
        }

        public Task<bool> Prepare(long transactionId, TransactionalResourceVersion? writeVersion, TransactionalResourceVersion? readVersion)
        {
            // only used by old alg
            throw new NotImplementedException();
        }
        public Task Abort(long transactionId)
        {
            // only used by old alg
            throw new NotImplementedException();
        }
        public Task Commit(long transactionId)
        {
            // only used by old alg
            throw new NotImplementedException();
        }

       #endregion
    }


}
