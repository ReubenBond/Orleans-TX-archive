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
using Orleans.EventSourcing.CustomStorage;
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
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TOperation">A common base class for the events</typeparam>
    /// </summary>
    public partial class TransactionalJournaledState2<TState, TOperation> :
        ITransactionalResource,
        ITransactionalJournaledState2<TState, TOperation>,
        IConfigurableTransactionalJournaledState,
        IGrainBinder,
        IConflictOracle<TOperation>,
        ICustomStorageInterface<StorageModel2<TState, TOperation>, StorageModel2<TState, TOperation>.IEvent>

        where TState : class, new()
    {
        private readonly IServiceProvider serviceProvider;
        private readonly SerializationManager serializationManager;

        private TransactionalJournaledStateConfiguration config;
        private ITransactionalResource transactionalResource;
        private ICustomTransactionalStorage<TState, TOperation> customStorage;
        private Logger logger;


        //private TimeSpan DebuggerAllowance = Debugger.IsAttached ? TimeSpan.FromMinutes(5) : TimeSpan.FromTicks(0);
        private TimeSpan DebuggerAllowance = TimeSpan.FromTicks(0);

        // max time the TM will wait for prepare phase to complete
        private TimeSpan PrepareTimeout => TimeSpan.FromSeconds(25) + DebuggerAllowance;

        // max time a group can occupy the lock
        private TimeSpan LockTimeout => TimeSpan.FromSeconds(18) + DebuggerAllowance;

        // max time a transaction will wait for the lock to become available
        private TimeSpan LockAcquireTimeout => TimeSpan.FromSeconds(20) + DebuggerAllowance;


        private TimeSpan RemoteTransactionPingFrequency => TimeSpan.FromSeconds(60);
        private static TimeSpan ConfirmationRetryDelay => TimeSpan.FromSeconds(30);
        private static int ConfirmationRetryLimit => 3;


        // the queues handling the various stages
        private CommitQueue<TOperation> commitQueue;

        private List<StorageModel2<TState, TOperation>.IEvent> storageQueue;
        private List<Action> postStorageQueue;
        
        private Status problemFlag;
        private int failCounter;

        // the worker that is servicing the commit stage and the storage queues
        private BatchWorker storageWorker;

        // configuration flag for the transaction algorithm
        private static bool DisableEarlyLockRelease;

        // collection tasks
        private Dictionary<Guid, Task> collectionTasks = new Dictionary<Guid, Task>();

        private Dictionary<DateTime, PMessages> unprocessedPreparedMessages;
        private class PMessages
        {
            public int Count;
            public Status Status;
        }

        // local mirror of storage
        private StorageModel2<TState, TOperation> storageModel;
        private int storageVersion;

        // cached state 
        private TState cachedCurrentState;
        private DateTime clock;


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
        /// Construct a TransactionalJournaledStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalJournaledState2(
            IServiceProvider serviceProvider,
            SerializationManager serializationManager,
            GlobalConfiguration config,
            IGrainFactory grainFactory
            )
        {
            this.serviceProvider = serviceProvider;
            this.serializationManager = serializationManager;
            this.storageWorker = new BatchWorkerFromDelegate(ServiceTheQueues);
            DisableEarlyLockRelease = config.Transactions.DisableEarlyLockRelease;
            commitQueue = new NewCommitQueue<TOperation>();

            if (serializerSettings == null)
            {
                serializerSettings = OrleansJsonSerializer.GetDefaultSerializerSettings(serializationManager, grainFactory);
                serializerSettings.TypeNameHandling = TypeNameHandling.Auto;
                serializerSettings.PreserveReferencesHandling = PreserveReferencesHandling.None;
                serializerSettings.Converters.Add(new TransactionalResourceJsonConverter(grainFactory));
            }
        }

        public void Configure(TransactionalJournaledStateConfiguration configuration)
        {
            config = configuration;
        }

        public IEnumerable<TOperation> EnumerateEventsSinceStableVersion(bool includeEventsInLock)
        {
            // use all the events in the commit queue, in order
            foreach (var c in commitQueue.NonPersistedElements)
                if (c.Events != null)
                    foreach (var e in c.Events)
                        yield return e;

            // use all the events belonging to currently active transactions (order is irrelevant)
            if (includeEventsInLock && currentGroup != null)
                foreach (var kvp in currentGroup)
                    foreach (var e in kvp.Value.Writes)
                        yield return e;
        }
    
        private TState ConstructMutableVersion(TState from, IEnumerable<TOperation> changes)
        {
            TState copy = (TState)serializationManager.DeepCopy(from);

            foreach (var c in changes)
            {
                ApplyUserTransitionFunction(copy, c);
            }

            return copy;
        }

        // wrap user application function in try-catch block that logs exception
        private void ApplyUserTransitionFunction(TState state, TOperation @event)
        {
            try
            {
                OperationSemantics.Apply(state, @event);
            }
            catch (Exception e)
            {
                logger.Warn(444, $"{logIdentity} Caught exception in user code for applying event", e);
            }
        }

        #region commit queue operations

        private void QueueStorageEvent(StorageModel2<TState,TOperation>.IEvent evt)
        {
            if (storageQueue == null)
                storageQueue = new List<StorageModel2<TState, TOperation>.IEvent>();
            storageQueue.Add(evt);
        }

        private void QueuePostStorageEvent(Action action)
        {
            if (postStorageQueue == null)
                postStorageQueue = new List<Action>();
            postStorageQueue.Add(action);
        }

        private static int LockQueueSize(LockGroup g)
        {
            return g == null ? 0 : g.Count + LockQueueSize(g.Next);
        }

        private async Task ServiceTheQueues()
        {
            try
            {
                if (problemFlag != Status.Ok)
                {
                    logger.Info($"{logIdentity} restoring state after status={problemFlag}");
                    await Restore();
                }

                int commitbatchsize = 0;
                int blockedRemote = 0;
                int blockedLocal = 0;
                List<TransactionRecord<TOperation>> prepareTimeouts = null;

                // walk through all transactions that are at bottom, i.e. have no more deps
                foreach (var rec in commitQueue.AssembleBatch())
                {
                    if (!rec.ReadyToBatch)
                    {
                        CheckTransactionProgress(rec, ref prepareTimeouts);
                    }
                    if (rec.ReadyToBatch)
                    {
                        CollectEventsForBatch(rec);
                        commitbatchsize++;
                    }
                    else // keep stats
                    {
                        if (rec.Role == CommitRole.LocalCommit)
                            blockedLocal++;
                        else
                            blockedRemote++;
                    }
                }

                // abort transactions that have timed out
                if (prepareTimeouts != null)
                {
                    foreach (var p in prepareTimeouts)
                    {
                        AbortCommits(p, Status.PrepareTimeout);
                    }
                    WakeUpWaiters();
                }

                // send everything to storage as a batch
                if (commitbatchsize > 0
                    || storageQueue?.Count > 0
                    || postStorageQueue?.Count > 0
                    )
                {
                    if (commitbatchsize > 0 && logger.IsVerbose)
                    {
                        int lQ = currentGroup == null ? 0 : currentGroup.Count;
                        int wQ = currentGroup == null ? 0 : LockQueueSize(currentGroup.Next);
                        logger.Verbose($"{logIdentity} batchcommit={commitbatchsize} cQ={commitQueue.Count} lQ={lQ} wQ={wQ} cQb={commitQueue.BufferSize} #bL={blockedLocal} #bR={blockedRemote}");
                    }

                    // remove the entries we are servicing in this batch from the queues
                    // so new queues can be started while we process the batch
                    var storageEventsForThisBatch = storageQueue;
                    var postStorageActionsForThisBatch = postStorageQueue;
                    storageQueue = null;
                    postStorageQueue = null;

                    if (storageEventsForThisBatch != null)
                    {
                        // apply storage events to actual storage
                        var success = await ApplyUpdatesToStorage(storageEventsForThisBatch, storageVersion);
                        if (!success)
                        {
                            problemFlag = Status.StorageConflict;
                            throw new InconsistentStateException("version changed in storage");
                        }
                    }

                    // apply storage events to storage model
                    if (storageEventsForThisBatch != null)
                    {
                        foreach (var e in storageEventsForThisBatch)
                        {
                            e.Apply(storageModel, ApplyUserTransitionFunction);
                        }
                        storageVersion += storageEventsForThisBatch.Count;
                    }

                    // run post-storage actions
                    if (postStorageActionsForThisBatch != null)
                    {
                        foreach (var action in postStorageActionsForThisBatch)
                        {
                            action();
                        }
                    }
                }

                var trimmed = commitQueue.Trim();

                if (logger.IsVerbose2)
                {
                    logger.Verbose2($"{logIdentity} trimmed={trimmed} count={commitQueue.Count} buffersize={commitQueue.BufferSize}");
                }

                failCounter = 0;
            }
            catch (Exception e)
            {
                logger.Warn(888, $"{logIdentity} exception in storageWorker", e);

                if (problemFlag == Status.Ok)
                {
                    problemFlag = Status.UnknownException;
                }

                if (++failCounter < 10)
                {
                    await Task.Delay(100);

                    storageWorker.Notify();
                }
                else
                {
                    // bail out
                    logger.Warn(999, $"{logIdentity} storageWorker is bailing out", e);
                }
            }
        }

       

        private void CheckTransactionProgress(TransactionRecord<TOperation> record, ref List<TransactionRecord<TOperation>> prepareTimeouts)
        {
            switch (record.Role)
            {
                case CommitRole.LocalCommit:
                    {
                        // check for timeout periodically
                        if (record.WaitingSince + PrepareTimeout <= DateTime.UtcNow)
                        {
                            if (prepareTimeouts == null)
                                prepareTimeouts = new List<TransactionRecord<TOperation>>();
                            prepareTimeouts.Add(record);
                        }
                        else
                        {
                            storageWorker.Notify(record.WaitingSince + PrepareTimeout);

                            if (logger.IsVerbose2)
                                logger.Verbose2($"{logIdentity} waiting on: LocalCommitEntry {record.Timestamp:o} WaitCount={record.WaitCount}");
                        }
                        break;
                    }

                case CommitRole.RemoteCommit:
                    {
                        if (record.PrepareIsPersisted && !record.LastSent.HasValue)
                        {
                            // send PreparedMessage to remote TM
                            record.TransactionManager.HandleOneWay(new PreparedMessage()
                            {
                                TransactionId = record.Id,
                                TimeStamp = record.Timestamp,
                                Participant = transactionalResource,
                                Status = Status.Ok
                            });
                            record.LastSent = DateTime.UtcNow;

                            if (!record.IsReadOnly)
                            {
                                storageWorker.Notify(record.LastSent.Value + RemoteTransactionPingFrequency);
                            }
                        }
                        else if (!record.IsReadOnly && record.LastSent.HasValue)
                        {
                            // send ping messages periodically to reactivate crashed TMs

                            if (record.LastSent + RemoteTransactionPingFrequency <= DateTime.UtcNow)
                            {
                                record.TransactionManager.HandleOneWay(new PingMessage()
                                {
                                    TransactionId = record.Id,
                                    TimeStamp = record.Timestamp,
                                    Participant = transactionalResource
                                });
                                record.LastSent = DateTime.UtcNow;
                            }
                            else
                            {
                                storageWorker.Notify(record.LastSent.Value + RemoteTransactionPingFrequency);
                            }
                        }

                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} waiting on: RemoteCommitEntry {record.Timestamp:o} IsReadOnly={record.IsReadOnly} PrepareIsPersisted={record.PrepareIsPersisted} LastSent={record.LastSent}");

                        break;
                    }

                default:
                    {
                        logger.Error(777, $"{logIdentity} internal error: impossible case");
                        throw new NotImplementedException();
                    }
            }
        }
 
        private void CollectEventsForBatch(TransactionRecord<TOperation> entry)
        {
            switch (entry.Role)
            {
                case CommitRole.LocalCommit:
                    {
                        // queue the prepare events   
                        QueueStorageEvent(new StorageModel2<TState, TOperation>.PrepareEvent()
                        {
                            TransactionId = entry.Id,
                            TimeStamp = entry.Timestamp,
                            Events = entry.Events,
                            TransactionManager = transactionalResource
                        });

                        // queue the commit event
                        var commitevent = new StorageModel2<TState, TOperation>.CommitEvent()
                        {
                            TransactionId = entry.Id,
                            TimeStamp = entry.Timestamp,
                            WriteParticipants = entry.WriteParticipants
                        };
                        QueueStorageEvent(commitevent);

                        // queue the confirmed event
                        QueueStorageEvent(new StorageModel2<TState, TOperation>.ConfirmedEvent()
                        {
                            TransactionId = entry.Id
                        });

                        // queue the completion mark and the response that goes back to TA
                        QueuePostStorageEvent(() =>
                        {
                            commitQueue.BatchDone(entry);

                            if (logger.IsVerbose2)
                            {
                                logger.Verbose2($"{logIdentity} committed {entry.Timestamp:o}");
                            }

                            entry.PromiseForTA.TrySetResult(true);
                        });


                        if (entry.WriteParticipants.Count > 1)
                        {
                            // after committing, we need to run a task to confirm and collect
                            QueuePostStorageEvent(() => RunConfirmationTask(commitevent));
                        }
                        else
                        {
                            // there are no remote write participants to notify, so we can finish it all in one shot
                            QueueStorageEvent(new StorageModel2<TState, TOperation>.CollectEvent()
                            {
                                TransactionId = entry.Id
                            });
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

                            QueuePostStorageEvent(() =>
                            {
                                commitQueue.BatchDone(entry);
                            });
                        }
                        else
                        {
                            // we must confirm in storage, and then respond to TM so it can collect
                            QueueStorageEvent(new StorageModel2<TState, TOperation>.ConfirmedEvent()
                            {
                                TransactionId = entry.Id
                            });
                            QueuePostStorageEvent(() =>
                            {
                                commitQueue.BatchDone(entry);

                                entry.ConfirmationResponsePromise.TrySetResult(Status.Ok);
                            });
                        }

                        break;
                    }

                case CommitRole.ReadOnly:
                    {
                        // we are a participant of a read-only transaction. Must store timestamp and then respond.
                        QueueStorageEvent(new StorageModel2<TState, TOperation>.ReadEvent()
                        {
                            TimeStamp = entry.Timestamp
                        });
                        QueuePostStorageEvent(() =>
                        {
                            commitQueue.BatchDone(entry);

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

        private void AbortCommits(TransactionRecord<TOperation> record, Status status)
        {
            if (commitQueue.Contains(record))
            {
                NotifyOfAbort(record, status);

                foreach (var r in commitQueue.CascadingAbort(record))
                {
                    NotifyOfAbort(record, Status.CascadingAbort);
                }

                AbortExecutingTransactions("due to cascading abort"); 
            }
        }

        private void NotifyOfAbort(TransactionRecord<TOperation> entry, Status status)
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
                            logger.Verbose2($"{logIdentity} aborting RemoteCommitEntry {entry.Id} status={status}");

                        if (entry.LastSent.HasValue)
                            return; // cannot abort anymore if we already sent prepare-ok message

                        entry.TransactionManager.HandleOneWay(new PreparedMessage()
                        {
                            TransactionId = entry.Id,
                            TimeStamp = entry.Timestamp,
                            Participant = transactionalResource,
                            Status = status
                        });
                        break;
                    }
                case CommitRole.LocalCommit:
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} aborting LocalCommitEntry {entry.Id} status={status}");

                        // reply to transaction agent
                        entry.PromiseForTA.TrySetException(new OrleansTransactionCommitException(status));

                        // tell remote participants
                        foreach (var p in entry.WriteParticipants)
                            if (p != transactionalResource)
                            {
                                p.HandleOneWay(new CancelMessage()
                                {
                                    TransactionId = entry.Id,
                                    TimeStamp = entry.Timestamp,
                                    Status = status
                                });
                            }

                        break;
                    }
                case CommitRole.ReadOnly:
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} aborting ReadEntry {entry.Id} status={status}");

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

        #region user operations

 
        // thanks to covariance, the following two applicators can serve as defaults for everyone
        private static IOperationSemantics<object, object> DefaultObjectApplicator = new DefaultOperationSemantics<object, object>();
        private static IOperationSemantics<object, ValueType> DefaultValueTypeApplicator = new DefaultOperationSemantics<object, ValueType>();

        public IOperationSemantics<TState, TOperation> OperationSemantics { get; set; } 
            = typeof(TOperation).IsValueType ?
                   (IOperationSemantics<TState, TOperation>) DefaultValueTypeApplicator 
                 : (IOperationSemantics<TState, TOperation>) DefaultObjectApplicator;


        public string logIdentity { get; set; } = null;

        bool IConflictOracle<TOperation>.Conflicts(TransactionRecord<TOperation> a, TransactionRecord<TOperation> b)
        {
            foreach (var w in a.Writes)
            {
                foreach (var w2 in b.Writes)
                {
                    if (!OperationSemantics.AreIndependent(w, w2))
                    {
                        return true;
                    }
                }
                foreach (var r in b.Reads)
                {
                    if (!OperationSemantics.AreIndependent(w, r))
                    {
                        return true;
                    }
                }
            }
            foreach (var r in a.Reads)
            {
                foreach (var w in b.Writes)
                {
                    if (! OperationSemantics.AreIndependent(r,w))
                    {
                        return true;
                    }
                }
            }
            return false;
        }


        public Task<TResult> PerformUpdate<TResult>(TOperation operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));

            return PerformWrite<TResult>(operation, true);
        }

        public Task PerformUpdate(TOperation operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));

            // use a dummy integer return type so we can avoid code duplication
            return PerformWrite<int>(operation, false);
        }

        private Task<TResult> PerformWrite<TResult>(TOperation operation, bool isMixed)
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartWrite {info}");

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.Id);
            }

            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            return EnterLock<TResult>(info.TransactionId, info.Priority, recordedaccesses, operation, false,
                new Task<TResult>(() =>
                {
                    // check if we expired while waiting
                    if (!currentGroup.TryGetValue(info.TransactionId, out var record))
                    {
                        throw new OrleansTransactionLockAcquireTimeoutException(info.TransactionId.ToString());
                    }

                    // merge the current clock into the transaction time stamp
                    record.Timestamp = MergeAndReadClock(info.TimeStamp);

                    if (logger.IsVerbose2)
                        logger.Verbose2($"{logIdentity} update-lock write {record.Id} {record.Timestamp:o}");

                    // record this write in the transaction info data structure
                    info.RecordWrite(transactionalResource, record.Timestamp);

                    // record this participant as a TM candidate
                    info.TMCandidate = transactionalResource;
                    info.TMNumPreds = info.TMNumPreds + 1;
  
                    // perform the write on the cachedCurrentState
                    TResult result = default(TResult);
                    try
                    {
                        if (isMixed)
                        {
                            result = OperationSemantics.Apply<TResult>(cachedCurrentState, operation);
                        }
                        else
                        {
                            OperationSemantics.Apply(cachedCurrentState, operation);
                        }
                        return result;
                    }
                    finally
                    {
                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} EndWrite {info} {result} {cachedCurrentState}");
                    }
                }
            ));
        }

        public string CurrentTransactionId => ((TransactionInfo2)TransactionContext.GetTransactionInfo()).Id;      

        /// <summary>
        /// Read the current state.
        /// </summary>
        public Task<TResult> PerformRead<TResult>(TOperation operation)
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (info.IsReadOnly)
            {
                var snapshot = ReadSnapshot(info);
                return Task.FromResult(OperationSemantics.Apply<TResult>(snapshot, operation));
            }

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartRead {info}");

            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            // schedule read access to happen under the lock
            return EnterLock<TResult>(info.TransactionId, info.Priority, recordedaccesses, operation, true,
                 new Task<TResult>(() =>
                 {
                     // check if our record is gone because we expired while waiting
                     if (!currentGroup.TryGetValue(info.TransactionId, out var record))
                     {
                         throw new OrleansTransactionLockAcquireTimeoutException(info.TransactionId.ToString());
                     }

                     // merge the current clock into the transaction time stamp
                     record.Timestamp = MergeAndReadClock(info.TimeStamp);

                     if (logger.IsVerbose2)
                         logger.Verbose2($"{logIdentity} update-lock read {record.Id} {record.Timestamp:o}");

                     // record this read in the transaction info data structure
                     info.RecordRead(transactionalResource, record.Timestamp);

                     // perform the read on the cachedCurrentState
                     TResult result = default(TResult);
                     try
                     {
                          result = OperationSemantics.Apply<TResult>(cachedCurrentState, operation);
                     }
                     finally
                     {
                         if (logger.IsVerbose2)
                             logger.Verbose2($"{logIdentity} EndRead {info} {result} {cachedCurrentState}");
                     }

                     return result;
                 }));
        }

        private TState ReadSnapshot(TransactionInfo2 info)
        {
            /* TODO
             
            var tentativeStorageView = storageAdaptor.TentativeView;

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} ReadSnapshot {info}");

            // first, check if the current version is the one we need. This is the most common case.
            if (info.TimeStamp >= tentativeStorageView.TentativeVersion)
            {
                return GetCachedCurrentState();
            }

            // next, check if we can recover the version by forwarding from the current stable state
            if (info.TimeStamp > tentativeStorageView.StableVersion)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = tentativeStorageView.PrepareRecords
                    .Where(r => r.TimeStamp <= info.TimeStamp)
                    .SelectMany(r => r.Events);

                return ConstructVersion(tentativeStorageView.StableState, changesSinceStable);
            }

            // last straw, maybe we can forwarding from the last confirmed stable state
            var confirmedStorageView = storageAdaptor.ConfirmedView;
            if (info.TimeStamp > confirmedStorageView.StableVersion)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = confirmedStorageView.PrepareRecords
                    .Where(r => r.TimeStamp <= info.TimeStamp)
                    .SelectMany(r => r.Events);

                return ConstructVersion(confirmedStorageView.StableState, changesSinceStable);
            }
            */

            // sorry, we can no longer get ahold of this version.
            throw new OrleansTransactionVersionDeletedException(info.TimeStamp.ToString());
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
        /// called on activation, and after storage conflicts.
        /// </summary>
        private async Task Restore()
        {
            // load clean state from storage
            var pair = await this.ReadStateFromStorage();
            storageModel = pair.Value;
            storageVersion = pair.Key;

            // abort active transactions, without waking up waiters just yet
            AbortExecutingTransactions("due to restore");

            // empty all queues, aborting all entries in the commit queue
            storageQueue = null;
            postStorageQueue = null;
            foreach (var entry in commitQueue.Elements)
            {
                NotifyOfAbort(entry, problemFlag);
            }
            commitQueue.Clear();

            // ensure clock is consistent with loaded state
            MergeClock(storageModel.TimeStamp);

            // reconstruct remote entries at bottom of commit queue from storage model
            foreach (var pr in storageModel.PrepareRecords.OrderBy(pr => pr.TimeStamp))
            {
                if (pr.TransactionManager != transactionalResource)
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} recover two-phase-commit {pr.TimeStamp:o}");

                    commitQueue.Add(new TransactionRecord<TOperation>()
                    {
                        Role = CommitRole.RemoteCommit,
                        Id = pr.TransactionId,
                        Timestamp = pr.TimeStamp,
                        Events = pr.Events,
                        TransactionManager = pr.TransactionManager,
                        PrepareIsPersisted = true,
                        LastSent = default(DateTime),
                        ConfirmationResponsePromise = null
                    }, this);
                }
            }

            // resume commit confirmations
            foreach (var cr in storageModel.CommitRecords)
            {
                RunConfirmationTask(cr);
            }

            // clear the problem flag
            problemFlag = Status.Ok;

            WakeUpWaiters();
        }

        /// <summary>
        /// called for transactions that do not enter prepare phase
        /// </summary>
        private void Abort(AbortRequest request)
        {
            // release the lock
            Rollback(request.TransactionId, "abort message from TA", false);

            WakeUpWaiters();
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

            WakeUpWaiters();

            // wait for promise, if TA expects a response
            return record.PromiseForTA?.Task ?? Task.CompletedTask;
        }

        private void DetermineCommitRole(TransactionRecord<TOperation> record, PrepareRequest request)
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

        private void EnqueueCommit(TransactionRecord<TOperation> record)
        {
            try
            {
                if (logger.IsVerbose2)
                    logger.Verbose2($"{logIdentity} start two-phase-commit {record.Id} {record.Timestamp:o}");

                commitQueue.Add(record, this);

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
                                    AbortCommits(record, info.Status);

                                    WakeUpWaiters();
                                }
                                unprocessedPreparedMessages.Remove(record.Timestamp);
                            }
                            break;
                        }

                    case CommitRole.RemoteCommit:
                        {
                            // optimization: can immediately proceed if dependency is implied
                            //bool behindRemoteEntryBySameTM = false;
                                //commitQueue.Count >= 2
                                //&& commitQueue[commitQueue.Count - 2] is TransactionRecord<TOperation> rce
                                //&& rce.Role == CommitRole.RemoteCommit
                                //&& rce.TransactionManager.Equals(record.TransactionManager);

                            if (record.NumberWrites > 0)
                            {
                                QueueStorageEvent(new StorageModel2<TState, TOperation>.PrepareEvent()
                                {
                                    TransactionId = record.Id,
                                    Events = record.Events,
                                    TimeStamp = record.Timestamp,
                                    TransactionManager = record.TransactionManager
                                });
                            }
                            else
                            {
                                QueueStorageEvent(new StorageModel2<TState, TOperation>.ReadEvent()
                                {
                                    TimeStamp = record.Timestamp,
                                });
                            }

                            QueuePostStorageEvent(() =>
                            {
                                if (logger.IsVerbose2)
                                {
                                    logger.Verbose2($"{logIdentity} prepared {record.Id} {record.Timestamp:o}");
                                }

                                record.PrepareIsPersisted = true;

                                storageWorker.Notify();

                                //if (behindRemoteEntryBySameTM)
                                //{
                                //// can send prepared message immediately after persisting prepare record
                                //record.TransactionManager.HandleOneWay(new PreparedMessage()
                                //    {
                                //        TransactionId = record.Id,
                                //        TimeStamp = record.Timestamp,
                                //        Participant = transactionalResource,
                                //        Status = Status.Ok
                                //    });
                                //    record.LastSent = DateTime.UtcNow;
                                //}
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
            if (commitQueue.TryGet(message.TransactionId, out var localEntry))
            {                
                if  (localEntry.Role != CommitRole.LocalCommit)  {
                    logger.Error(666, $"{logIdentity} transaction abort due to internal error in {nameof(Prepared)}: wrong commit type");
                    throw new NotImplementedException("wrong commit type");
                }

                if (message.Status == Status.Ok)
                {
                    localEntry.WaitCount--;

                    if (localEntry.WaitCount == 0)
                    {
                        storageWorker.Notify();
                    }
                }
                else
                {
                    AbortCommits(localEntry, message.Status);

                    WakeUpWaiters();
                }
            }
            else
            {
                // this message has arrived ahead of the commit request - we need to remember it

                if (unprocessedPreparedMessages == null)
                    unprocessedPreparedMessages = new Dictionary<DateTime, PMessages>();

                PMessages info;
                if (! unprocessedPreparedMessages.TryGetValue(message.TimeStamp, out info))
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
            if (! commitQueue.TryGet(request.TransactionId, out var remoteEntry))
                return; // must have already been removed

            if (remoteEntry.Role != CommitRole.RemoteCommit)  {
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
            if (!commitQueue.TryGet(request.TransactionId, out var record))
                return; // must have already been removed

            AbortCommits(record, request.Status);

            WakeUpWaiters();

            //ExitLockAtEnd(request.TimeStamp);

            QueueStorageEvent(new StorageModel2<TState, TOperation>.CancelledEvent()
            {
                TransactionId = request.TransactionId
            });


            storageWorker.Notify();
        }

        public void Ping(PingMessage message)
        {
            if (commitQueue.TryGet(message.TransactionId, out var record))
            {
                // no need to take action now - the transaction is still
                // in the commit queue and its status is not yet determined.
                // confirmation or cancellation will be sent after committing or aborting.

                return;
            }

            var cr = storageModel.CommitRecords.Find(r => r.TransactionId == message.TransactionId);

            if (cr != null)
            {
                // (re-)start a confirmation taks
                RunConfirmationTask(cr);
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


        private void RunConfirmationTask(StorageModel2<TState, TOperation>.CommitEvent cr)
        {
            if (!collectionTasks.ContainsKey(cr.TransactionId))
            {
                collectionTasks.Add(cr.TransactionId, ConfirmationTask(cr));
            }
        }

        private async Task ConfirmationTask(StorageModel2<TState, TOperation>.CommitEvent cr)
        {
            try
            {
                var tasks = new List<Task>();

                var request = new ConfirmRequest() {
                    TransactionId = cr.TransactionId,
                    TimeStamp = cr.TimeStamp
                };

                foreach (var p in cr.WriteParticipants)
                {
                    if (p != transactionalResource)
                    {
                        tasks.Add(ConfirmParticipant(p, request));
                    }
                }

                await Task.WhenAll(tasks);

                // all prepare records have been removed from all participants. 
                // Now we can remove the commit record.
                QueueStorageEvent(new StorageModel2<TState, TOperation>.CollectEvent()
                {
                    TransactionId = cr.TransactionId
                });

                collectionTasks.Remove(cr.TransactionId);

                storageWorker.Notify();
            }
            catch (Exception e)
            {
                // we are giving up for now.
                // if pinged or reloaded from storage, we'll try again.
                logger.Warn(333, $"{logIdentity} Could not notify/collect:", e);
            }
            finally
            {
                collectionTasks.Remove(cr.TransactionId);
            }
        }

        private async Task ConfirmParticipant(ITransactionalResource participant, ConfirmRequest request)
        {
            int retries = ConfirmationRetryLimit;
            while (true)
            {
                try
                {
                    await participant.HandleRpc(request);

                    // no exception means it worked.
                    return;
                }
                catch (Exception)
                {
                    if (retries-- > 0)
                    {
                        await Task.Delay(ConfirmationRetryDelay);
                        continue;
                    }
                    else
                    {
                        throw;
                    }
                }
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
            if (string.IsNullOrEmpty(logIdentity))
                logIdentity = transactionalResource.ToShortString();

            if (logger.IsVerbose)
                logger.Verbose("{0} Bind {1} {2}", logIdentity, grain, config.StateName);

            // setup custom storage
            if (!string.IsNullOrWhiteSpace(this.config.StorageName))
            {
                this.customStorage = serviceProvider.GetServiceByName<ICustomTransactionalStorage<TState, TOperation>>(
                        this.config.StorageName);
                // if not found, try to get a factory for it
                if (this.customStorage == null)
                {
                    var customStorageFactory = serviceProvider.GetServiceByName<ICustomTransactionalStorageFactory>(
                        this.config.StorageName);

                    if (customStorageFactory != null)
                    {
                        if (logger.IsVerbose)
                            logger.Verbose($"{logIdentity} using custom storage factory {this.config.StorageName}");

                        this.customStorage = customStorageFactory.Create<TState, TOperation>(logIdentity);
                    }
                }
                else
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} using custom storage {this.config.StorageName}");
                }
            }
            if (this.customStorage == null)
            {
                throw new OrleansException("this implementation requires a custom storage provider");
            }

            await this.customStorage.Initialize(grain, config.StateName, ApplyUserTransitionFunction);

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

        #region custom storage interface

        [Serializable]
        public class MetaData
        {
            public int StableVersion { get; set; }

            public int EventCount { get; set; }

            public DateTime TimeStamp { get; set; }

            public Dictionary<Guid, PrepareRecord> PrepareRecords { get; set; }

            public Dictionary<Guid, StorageModel2<TState, TOperation>.CommitEvent> CommitRecords { get; set; }
        }

        private string eTag;

        private MetaData metaData;

        private struct EventId
        {
            public Guid TransactionId { get; private set; }
            public int WriteNumber { get; private set; }

            public EventId(string source)
            {
                try
                {
                    var pos = source.IndexOf('#');
                    TransactionId = Guid.Parse(source.Substring(0, pos));
                    WriteNumber = int.Parse(source.Substring(pos + 1));
                }
                catch (Exception e)
                {
                    throw new FormatException($"cannot parse {nameof(EventId)}: {source}", e);
                }
            }

            public static string ToString(Guid transactionId, int WriteNumber)
            {
                return $"{transactionId}#{WriteNumber}";
            }
        }

        [Serializable]
        [Immutable]
        public struct PrepareRecord
        {
            public DateTime TimeStamp;

            public TransactionalExtensionExtensions.TransactionalResourceExtensionWrapper TransactionManager { get; set; }

            public int EventCount { get; set; }
        }

        public async Task<KeyValuePair<int, StorageModel2<TState, TOperation>>> ReadStateFromStorage()
        {
            var result = await this.customStorage.Load();

            if (string.IsNullOrEmpty(result.JsonMetaData))
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} Load fresh");

                // did not exist in storage yet
                metaData = new MetaData()
                {
                    StableVersion = 0,
                    EventCount = 0,
                    TimeStamp = default(DateTime),
                    PrepareRecords = new Dictionary<Guid, PrepareRecord>(),
                    CommitRecords = new Dictionary<Guid, StorageModel2<TState, TOperation>.CommitEvent>()
                };
            }
            else
            {
                metaData = JsonConvert.DeserializeObject<MetaData>(result.JsonMetaData, serializerSettings);

                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} Load v{metaData.StableVersion} {metaData.PrepareRecords.Count}p");
            }

            eTag = result.ETag;

            var model = new StorageModel2<TState, TOperation>()
            {
                StableState = result.StableState,
                TimeStamp = metaData.TimeStamp,
                PrepareRecords = new List<StorageModel2<TState, TOperation>.PrepareEvent>(),
                CommitRecords = new List<StorageModel2<TState, TOperation>.CommitEvent>()
            };

            // populate prepare records
            StorageModel2<TState, TOperation>.PrepareEvent cur = null;
            foreach (var kvp in result.PreparedEvents)
            {
                var id = new EventId(kvp.Key);
                if (id.WriteNumber == 0)
                {
                    var info = metaData.PrepareRecords[id.TransactionId];
                    cur = new StorageModel2<TState, TOperation>.PrepareEvent()
                    {
                        TransactionId = id.TransactionId,
                        Events = new List<TOperation>(info.EventCount),
                        TimeStamp = info.TimeStamp,
                        TransactionManager = (TransactionalExtensionExtensions.TransactionalResourceExtensionWrapper) info.TransactionManager
                    };
                    model.PrepareRecords.Add(cur);
                }
                cur.Events.Add(kvp.Value);
            }


            // populate commit records
            foreach(var kvp in metaData.CommitRecords)
            {
                model.CommitRecords.Add(kvp.Value);
            }
            

            return new KeyValuePair<int, StorageModel2<TState, TOperation>>(metaData.EventCount, model);
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<StorageModel2<TState, TOperation>.IEvent> updates, int expectedversion)
        {
            if (expectedversion != metaData.EventCount)
            {
                // somehow we got out of sync with storage
                return false;
            }

            // assemble the batches
            Dictionary<string, TOperation> prepares = new Dictionary<string, TOperation>();
            List<string> confirms = new List<string>();
            HashSet<string> cancels = new HashSet<string>();

            // count each type of event
            int prepare = 0;
            int read = 0;
            int commit = 0;
            int confirm = 0;
            int collect = 0;
            int cancel = 0;

            foreach (var e in updates)
            {

                if (e is StorageModel2<TState, TOperation>.ReadEvent readPrepareEvent)
                {
                    read++;

                    if (metaData.TimeStamp < readPrepareEvent.TimeStamp)
                        metaData.TimeStamp = readPrepareEvent.TimeStamp;
                }
                else if (e is StorageModel2<TState, TOperation>.PrepareEvent prepareEvent)
                {
                    prepare++;

                    if (metaData.TimeStamp < prepareEvent.TimeStamp)
                        metaData.TimeStamp = prepareEvent.TimeStamp;
                    metaData.PrepareRecords.Add(prepareEvent.TransactionId, new PrepareRecord()
                    {
                        TimeStamp = prepareEvent.TimeStamp,
                        TransactionManager = (TransactionalExtensionExtensions.TransactionalResourceExtensionWrapper) prepareEvent.TransactionManager,
                        EventCount = prepareEvent.Events.Count
                    });
                    for (int i = 0; i < prepareEvent.Events.Count; i++)
                    {
                        prepares.Add(EventId.ToString(prepareEvent.TransactionId, i), prepareEvent.Events[i]);
                    }
                }
                else if (e is StorageModel2<TState, TOperation>.ConfirmedEvent confirmedEvent)
                {
                    confirm++;

                    // only applies if prepare record has not been removed already
                    if (metaData.PrepareRecords.TryGetValue(confirmedEvent.TransactionId, out var r))
                    {
                        metaData.PrepareRecords.Remove(confirmedEvent.TransactionId);
                        for (int i = 0; i < r.EventCount; i++)
                        {
                            confirms.Add(EventId.ToString(confirmedEvent.TransactionId, i));
                        }

                        metaData.StableVersion++;
                    }
                }
                else if (e is StorageModel2<TState, TOperation>.CancelledEvent cancelledEvent)
                {
                    cancel++;

                    // only applies if prepare record has not been removed already
                    if (metaData.PrepareRecords.TryGetValue(cancelledEvent.TransactionId, out var r))
                    {
                        metaData.PrepareRecords.Remove(cancelledEvent.TransactionId);
                        for (int i = 0; i < r.EventCount; i++)
                        {
                            var key = EventId.ToString(cancelledEvent.TransactionId, i);
                            if (prepares.ContainsKey(key))
                            {
                                // cancel out without ever going to storage
                                prepares.Remove(key);
                            }
                            else
                            {
                                cancels.Add(key);
                            }
                        }
                    }
                }
                else if (e is StorageModel2<TState, TOperation>.CommitEvent commitEvent)
                {
                    commit++;

                    metaData.CommitRecords[commitEvent.TransactionId] = commitEvent;
                }
                else if (e is StorageModel2<TState, TOperation>.CollectEvent collectEvent)
                {
                    collect++;

                    metaData.CommitRecords.Remove(collectEvent.TransactionId);
                }
            }
            metaData.EventCount += updates.Count;

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} Store batchsize={updates.Count} [{read}r {prepare}p {commit}c {confirm}cf {collect}cl {cancel}cc]");

            // write to storage
            try
            {
                var jsonMetaData = JsonConvert.SerializeObject(metaData, serializerSettings);
                eTag = await this.customStorage.UpdateStorage(eTag, jsonMetaData, prepares, confirms, cancels);

                // all updates were successfully applied to storage.
                return true;
            }
            // storage conflicts are reported by returning false
            catch (EtagViolationException e)
            {
                logger.Info("{0} reload from storage triggered by e-tag mismatch {1}", logIdentity, e);

                return false;
            }
            // other exceptions are left for the adaptor to catch and report
        }

        static JsonSerializerSettings serializerSettings;

       

        #endregion
    }


}
