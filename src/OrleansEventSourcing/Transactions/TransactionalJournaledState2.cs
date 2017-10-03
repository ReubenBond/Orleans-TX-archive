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

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TOperation">A common base class for the events</typeparam>
    /// </summary>
    public class TransactionalJournaledState2<TState, TOperation> :
        ITransactionalResource,
        ITransactionalJournaledState2<TState, TOperation>,
        IConfigurableTransactionalJournaledState,
        IGrainBinder,
        ICustomStorageInterface<StorageModel2<TState, TOperation>, StorageModel2<TState, TOperation>.IEvent>

        where TState : class, new()
    {
        private readonly IServiceProvider serviceProvider;
        private readonly SerializationManager serializationManager;

        private TransactionalJournaledStateConfiguration config;
        private ITransactionalResource transactionalResource;
        private ICustomTransactionalStorage<TState, TOperation> customStorage;
        private Logger logger;
        private string logIdentity;

        private TimeSpan TransactionTimeout => Debugger.IsAttached ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(20);
        private TimeSpan RemoteTransactionPingFrequency => TimeSpan.FromSeconds(60);

        private TimeSpan LockTimeout => TimeSpan.FromSeconds(10); //Debugger.IsAttached ? TimeSpan.FromMinutes(30) : TimeSpan.FromSeconds(20);
        private static TimeSpan ConfirmationRetryDelay => TimeSpan.FromSeconds(30);
        private static int ConfirmationRetryLimit => 3;

        // the queues handling the various stages
        private CommitQueue<TOperation> commitQueue;
        private List<StorageModel2<TState, TOperation>.IEvent> storageQueue;
        private List<Action> postStorageQueue;
        private Status problemFlag;
        private int failCounter;

        // the worker that is servicing the queues
        private BatchWorker storageWorker;

        // configuration flag for the transaction algorithm
        private static bool DisableEarlyLockRelease;

        // collection tasks
        private Dictionary<DateTime, Task> collectionTasks = new Dictionary<DateTime, Task>();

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

        // the lock used for 2-phase locking concurrency control
        private Guid? currentTransaction;
        private DateTime currentTransactionPriority;
        private PriorityMutex waitList;
        //private SemaphoreSlim waitList = new SemaphoreSlim(1);
        private DateTime? committing;

        // operations belonging to current unprepared transaction
        private List<TOperation> events = new List<TOperation>();
        private int readCount;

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

        // queue of transactions waiting to acquire the lock

        private async Task EnterLock(Guid transactionId, DateTime priority, AccessCounter recordedAccesses)
        {

            if (currentTransaction != transactionId)
            {
                // check if we were supposed to already hold this lock
                if (recordedAccesses.Reads + recordedAccesses.Writes > 0)
                {
                    throw new OrleansBrokenTransactionLockException(transactionId.ToString());
                }

                // wait-die: if a younger transaction holds the lock, kick it out
                if (currentTransaction != null && currentTransactionPriority > priority)
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} lock-break because of wait-die {currentTransaction}");

                    Rollback(false);
                }
                else
                {
                    await waitList.WaitAsync(transactionId, priority);
                }

                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} lock-acquire {transactionId}");

                currentTransaction = transactionId;
                currentTransactionPriority = priority;

                LockBreaker().Ignore();
            }
           
        }

        private bool ExitLockOnPrepare(Guid transactionId, DateTime timeStamp)
        {
            if (currentTransaction == transactionId)
            {
                if (!DisableEarlyLockRelease)
                {
                    if (logger.IsVerbose)
                        logger.Verbose($"{logIdentity} early lock-release {transactionId} {timeStamp:o}");

                    currentTransaction = null;

                    waitList.Release();
                }
                else
                {
                    committing = timeStamp;
                }
                return true;
            }
            else
            {
                return false;
            }
        }

        private void ExitLockOnAbort(Guid transactionId)
        {
            if (currentTransaction == transactionId && !committing.HasValue)
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} lock-release on abort {transactionId}");

                Rollback();
            }
        }

        private void ExitLockAtEnd(DateTime timeStamp)
        {
            if (committing == timeStamp)
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} lock-release at end {currentTransaction} {committing.Value:o}");

                committing = null;

                currentTransaction = null;

                waitList.Release();
            }
        }

        private async Task LockBreaker()
        {
            var cur = currentTransaction.Value;

            await Task.Delay(LockTimeout);

            if (cur == currentTransaction && !committing.HasValue)
            {
                logger.Warn(555, $"{logIdentity} lock-timeout for transaction {currentTransaction}");

                Rollback();
            }
        }

        private void Rollback(bool releaseNext = true)
        {
            currentTransaction = null;

            if (events.Count > 0)
            {
                InvalidateCachedCurrentState();
                events.Clear();
            }

            readCount = 0;

            //lastTimestamp = ? we are not rolling back timestamps. No need.

            if (releaseNext)
                waitList.Release();
        }


        /// <summary>
        /// Construct a TransactionalJournaledStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalJournaledState2(
            IServiceProvider serviceProvider,
            SerializationManager serializationManager,
            GlobalConfiguration config
            )
        {
            this.serviceProvider = serviceProvider;
            this.serializationManager = serializationManager;
            this.storageWorker = new BatchWorkerFromDelegate(ServiceTheQueues);
            DisableEarlyLockRelease = config.Transactions.DisableEarlyLockRelease;
        }

        public void Configure(TransactionalJournaledStateConfiguration configuration)
        {
            config = configuration;
        }

        private TState GetCachedCurrentState()
        {
            if (cachedCurrentState == null)
            {
                cachedCurrentState = ConstructMutableVersion(storageModel.StableState, CollectEvents());
            }
            return cachedCurrentState;
        }
        private void UpdateCachedCurrentState(TOperation @event)
        {
            if (cachedCurrentState != null)
            {
                ApplyUserTransitionFunction(cachedCurrentState, @event);
            }
        }

        public IEnumerable<TOperation> CollectEvents()
        {
            // use all the events in the commit queue
            foreach (var c in commitQueue.Elements)
                if (c.Events != null)
                    foreach (var e in c.Events)
                        yield return e;

            // plus the events done by the current transaction, if any
            foreach (var e in events)
                yield return e;
        }

        private void InvalidateCachedCurrentState()
        {
            cachedCurrentState = null;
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
                OperationApplicator.Apply(state, @event);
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

        private async Task ServiceTheQueues()
        {
            try
            {
                top:

                if (problemFlag != Status.Ok)
                {
                    await Restore();
                }

                // check if there is a committable batch of entries at the bottom of the storage queue
                int commitbatchsize = 0;
                while (commitbatchsize < commitQueue.Count && commitQueue[commitbatchsize].ReadyToBatch)
                {
                    commitbatchsize++;
                }

                // if we have any events we can send to storage, do it now
                if (commitbatchsize > 0
                    || storageQueue?.Count > 0
                    || postStorageQueue?.Count > 0
                    )
                {
                    // collect events for the batch
                    CollectEventsForBatch(commitbatchsize);

                    if (commitbatchsize > 0 && logger.IsVerbose)
                    {
                        var r = commitQueue.Count > commitbatchsize ? commitQueue[commitbatchsize].ToString() : "";
                        logger.Verbose($"{logIdentity} batchcommit={commitbatchsize} leave={commitQueue.Count - commitbatchsize} {r}");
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

                    // it's all committed now
                    commitQueue.RemoveFromFront(commitbatchsize);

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

                    goto top; // start over - see if there are more batches we can do
                }

                // there is nothing we can send to storage
                // but we may need to work on the bottom commit entry to advance it

                if (commitQueue.Count > 0)
                {
                    var bottom = commitQueue[0];
                    var now = DateTime.UtcNow;
                    DateTime? nextcheck = null;

                    if (bottom is LocalCommitEntry<TOperation> localEntry)
                    {
                        // check for timeout periodically
                        if (localEntry.WaitingSince + TransactionTimeout <= now)
                        {
                            AbortCommits(Status.PrepareTimeout);
                        }
                        else
                        {
                            nextcheck = localEntry.WaitingSince + TransactionTimeout;

                            if (logger.IsVerbose2)
                                logger.Verbose2($"{logIdentity} {commitQueue.Count} waiting on: LocalCommitEntry {localEntry.TimeStamp:o} WaitCount={localEntry.WaitCount}");
                        }
                    }

                    else if (bottom is RemoteCommitEntry<TOperation> remoteEntry)
                    {
                        if (remoteEntry.PrepareIsPersisted && !remoteEntry.LastSent.HasValue)
                        {
                            // send PreparedMessage to remote TM
                            await remoteEntry.TransactionManager.HandleOneWay(new PreparedMessage()
                            {
                                TimeStamp = remoteEntry.TimeStamp,
                                Participant = transactionalResource,
                                Status = Status.Ok
                            });
                            remoteEntry.LastSent = now;

                            if (remoteEntry.IsReadOnly)
                            {
                                storageWorker.Notify(); // we are ready to batch now
                            }
                            else
                            {
                                nextcheck = remoteEntry.LastSent + RemoteTransactionPingFrequency;
                            }
                        }

                        else if (!remoteEntry.IsReadOnly && remoteEntry.LastSent.HasValue)
                        {
                            // send ping messages periodically to reactivate crashed TMs

                            if (remoteEntry.LastSent + RemoteTransactionPingFrequency <= now)
                            {
                                await remoteEntry.TransactionManager.HandleOneWay(new PingMessage()
                                {
                                    TimeStamp = remoteEntry.TimeStamp,
                                    Participant = transactionalResource
                                });
                                remoteEntry.LastSent = now;
                            }
                            else
                            {
                                nextcheck = remoteEntry.LastSent + RemoteTransactionPingFrequency;
                            }
                        }

                        if (logger.IsVerbose2)
                            logger.Verbose2($"{logIdentity} {commitQueue.Count} waiting on: RemoteCommitEntry {remoteEntry.TimeStamp:o} IsReadOnly={remoteEntry.IsReadOnly} PrepareIsPersisted={remoteEntry.PrepareIsPersisted} LastSent={remoteEntry.LastSent}");
                    }

                    else
                    {
                        logger.Error(777, $"{logIdentity} internal error: impossible case");
                    }

                    if (nextcheck.HasValue)
                    {
                        CheckAgainIn(nextcheck.Value, now).Ignore();
                    }
                }


                failCounter = 0;
            }
            catch (Exception e)
            {
                logger.Warn(888, "{logIdentity} exception in storageWorker", e);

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

        private async Task CheckAgainIn(DateTime time, DateTime now)
        {
            if (nextCheckScheduled.HasValue && nextCheckScheduled.Value < time)
                return; // not needed

            nextCheckScheduled = time;

            await Task.Delay(time - now);

            if (nextCheckScheduled == time)
                nextCheckScheduled = null;

            storageWorker.Notify();
        }
        private DateTime? nextCheckScheduled = null;


        private void CollectEventsForBatch(int batchsize)
        {
            // collect events for batch
            for (int i = 0; i < batchsize; i++)
            {
                var entry = commitQueue[i];

                if (entry is LocalCommitEntry<TOperation> localEntry)
                {
                    // queue the prepare events   
                    QueueStorageEvent(new StorageModel2<TState, TOperation>.PrepareEvent()
                    {
                        TimeStamp = localEntry.TimeStamp,
                        Events = localEntry.Events,
                        TransactionManager = transactionalResource
                    });

                    // queue the commit event
                    var commitevent = new StorageModel2<TState, TOperation>.CommitEvent()
                    {
                        TimeStamp = localEntry.TimeStamp,
                        WriteParticipants = localEntry.WriteParticipants
                    };
                    QueueStorageEvent(commitevent);

                    // queue the confirmed event
                    QueueStorageEvent(new StorageModel2<TState, TOperation>.ConfirmedEvent()
                    {
                        TimeStamp = localEntry.TimeStamp
                    });

                    // queue the response that goes back to TA
                    QueuePostStorageEvent(() =>
                    {
                        if (logger.IsVerbose2)
                        {
                            logger.Verbose2($"{logIdentity} committed {localEntry.TimeStamp:o}");
                        }
                        localEntry.Promise.TrySetResult(Status.Ok);
                    });

                    
                    if (localEntry.WriteParticipants.Count > 1)
                    {
                        // after committing, we need to run a task to confirm and collect
                        QueuePostStorageEvent(() => RunConfirmationTask(commitevent));
                    }
                    else
                    {
                        // there are no remote write participants to notify, so we can finish it all in one shot
                        QueueStorageEvent(new StorageModel2<TState, TOperation>.CollectEvent()
                        {
                            TimeStamp = localEntry.TimeStamp
                        });
                    }
                }
                else if (entry is RemoteCommitEntry<TOperation> remoteEntry)
                {
                    if (remoteEntry.ConfirmationResponsePromise == null)
                    {
                        // this is a read-only participant that has sent
                        // its prepared message.
                        // So we are really done and need not store or do anything.
                    }
                    else
                    {
                        // we must confirm in storage, and then respond to TM so it can collect
                        QueueStorageEvent(new StorageModel2<TState, TOperation>.ConfirmedEvent()
                        {
                            TimeStamp = remoteEntry.TimeStamp
                        });
                        QueuePostStorageEvent(() =>
                        {
                            remoteEntry.ConfirmationResponsePromise.TrySetResult(Status.Ok);
                        });
                    }
                }
                else if (entry is ReadEntry<TOperation> readEntry)
                {
                    // we are a participant of a read-only transaction. Must store timestamp and then respond.
                    QueueStorageEvent(new StorageModel2<TState, TOperation>.ReadEvent()
                    {
                        TimeStamp = readEntry.TimeStamp
                    });
                    QueuePostStorageEvent(() =>
                    {
                        readEntry.Promise.TrySetResult(Status.Ok);
                    });
                }
            }
        }

        private void AbortCommits(Status status, int from = 0)
        {
            // emtpy the back of the commit queue, starting at specified position
            for (int i = from; i < commitQueue.Count; i++)
            {
                var entry = commitQueue[i];
                if (entry is RemoteCommitEntry<TOperation> remoteEntry)
                {
                    AbortRemoteEntry(remoteEntry, i == from ? status : Status.CascadingAbort);
                }
                else if (entry is LocalCommitEntry<TOperation> localEntry)
                {
                    AbortLocalEntry(localEntry, i == from ? status : Status.CascadingAbort);
                }
                else if (entry is ReadEntry<TOperation> readEntry)
                {
                    AbortReadEntry(readEntry, i == from ? status : Status.CascadingAbort);
                }
            }
            commitQueue.RemoveFromBack(commitQueue.Count - from);

            if (currentTransaction != null)
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} break-lock on cascading abort {currentTransaction}");

                Rollback();
            }
        }

        private void AbortRemoteEntry(RemoteCommitEntry<TOperation> remoteEntry, Status status)
        {
            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} aborting RemoteCommitEntry {remoteEntry.TimeStamp:o} status={status}");

            if (remoteEntry.LastSent.HasValue)
                return; // cannot abort anymore if we already sent prepare-ok message

            remoteEntry.TransactionManager.HandleOneWay(new PreparedMessage()
            {
                TimeStamp = remoteEntry.TimeStamp,
                Participant = transactionalResource,
                Status = status
            });
        }

        private void AbortLocalEntry(LocalCommitEntry<TOperation> localEntry, Status status)
        {
            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} aborting LocalCommitEntry {localEntry.TimeStamp:o} status={status}");

            // reply to transaction agent
            localEntry.Promise.TrySetResult(status);

            // tell remote participants
            foreach (var p in localEntry.WriteParticipants)
                if (p != transactionalResource)
                {
                    p.HandleOneWay(new CancelMessage()
                    {
                        TimeStamp = localEntry.TimeStamp,
                        Status = status
                    });
                }
        }

        private void AbortReadEntry(ReadEntry<TOperation> localEntry, Status status)
        {
            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} aborting ReadEntry {localEntry.TimeStamp:o} status={status}");

            // reply to transaction agent
            localEntry.Promise.TrySetResult(status);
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

 
        // thanks to covariance, the following two applicators can serve as defaults for everyone
        private static IOperationApplicator<object, object> DefaultObjectApplicator = new DefaultOperationApplicator<object, object>();
        private static IOperationApplicator<object, ValueType> DefaultValueTypeApplicator = new DefaultOperationApplicator<object, ValueType>();

        public IOperationApplicator<TState, TOperation> OperationApplicator { get; set; } 
            = typeof(TOperation).IsValueType ?
                   (IOperationApplicator<TState, TOperation>) DefaultValueTypeApplicator 
                 : (IOperationApplicator<TState, TOperation>) DefaultObjectApplicator;


        public Task<TResult> PerformUpdate<TResult>(TOperation operation)
        {
            return PerformOperation<TResult>(operation, true);
        }

        public Task PerformUpdate(TOperation operation)
        {
            // use a dummy integer return type so we can avoid code duplication
            return PerformOperation<int>(operation, false);
        }


        public async Task<TResult> PerformOperation<TResult>(TOperation operation, bool isMixed)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));

            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartWrite {info}");

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.Id);
            }

            
            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            await EnterLock(info.TransactionId, info.Priority, recordedaccesses);

            var writeNumber = events.Count + 1;

            var timeStamp = MergeAndReadClock(info.TimeStamp);

            var count = info.RecordWrite(transactionalResource, timeStamp);

            if (writeNumber < count)
            {
                throw new OrleansValidationFailedException(info.Id);
            }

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

            TResult result = default(TResult);

            if (! isMixed)
            {
                events.Add(operation);
                UpdateCachedCurrentState(operation);
            }
            else
            {
                var state = GetCachedCurrentState();
                try
                {
                    result = OperationApplicator.Apply<TResult>(state, operation);
                }
                catch
                {
                    InvalidateCachedCurrentState(); // undo any changes
                    throw;
                }
                events.Add(operation); // skipped if exception in code!
            }    

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} EndWrite #{writeNumber} {info} {cachedCurrentState}");

            return result;
        }


        /// <summary>
        /// Read the current state.
        /// </summary>
        public async Task<TResult> PerformRead<TResult>(TOperation operation)
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (info.IsReadOnly)
            {
                return OperationApplicator.Apply<TResult>(ReadSnapshot(info), operation);
            }

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} StartRead {info}");

            info.Participants.TryGetValue(transactionalResource, out var recordedaccesses);

            await EnterLock(info.TransactionId, info.Priority, recordedaccesses);

            var timeStamp = MergeAndReadClock(info.TimeStamp);

            readCount++;

            var count = info.RecordRead(transactionalResource, timeStamp);

            if (readCount < count)
            {
                throw new OrleansValidationFailedException(info.Id);
            }

            var cur =  GetCachedCurrentState();

            if (logger.IsVerbose2)
                logger.Verbose2($"{logIdentity} EndRead {info} {cur}");

            return OperationApplicator.Apply<TResult>(cur, operation);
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

            // abort active transaction
            if (currentTransaction != null)
            {
                if (logger.IsVerbose)
                    logger.Verbose($"{logIdentity} break-lock on restore {currentTransaction}");

                Rollback();
            }

            // invalidate cached state  
            InvalidateCachedCurrentState();

            // empty all queues, aborting all entries in the commit queue
            storageQueue = null;
            postStorageQueue = null;
            foreach (var entry in commitQueue.Elements)
            {
                if (entry is RemoteCommitEntry<TOperation> remoteEntry)
                {
                    AbortRemoteEntry(remoteEntry, problemFlag);
                }
                else if (entry is LocalCommitEntry<TOperation> localEntry)
                {
                    AbortLocalEntry(localEntry, problemFlag);
                }
                else if (entry is ReadEntry<TOperation> readEntry)
                {
                    AbortReadEntry(readEntry, problemFlag);
                }
            }
            commitQueue.Clear();

            // ensure clock is consistent with loaded state
            MergeClock(storageModel.TimeStamp);

            // reconstruct remote entries at bottom of commit queue from storage model
            foreach (var pr in storageModel.PrepareRecords)
            {
                if (pr.TransactionManager != transactionalResource)
                    commitQueue.Add(new RemoteCommitEntry<TOperation>()
                    {
                        TimeStamp = pr.TimeStamp,
                        Events = pr.Events,
                        TransactionManager = pr.TransactionManager,
                        PrepareIsPersisted = true,
                        LastSent = default(DateTime),
                        ConfirmationResponsePromise = null
                    });

            }

            // resume commit confirmations
            foreach (var cr in storageModel.CommitRecords)
            {
                RunConfirmationTask(cr);
            }

            // clear the problem flag
            problemFlag = Status.Ok;
        }

        /// <summary>
        /// called for transactions that do not enter prepare phase
        /// </summary>
        private void Abort(AbortRequest request)
        {
            // release the lock
            ExitLockOnAbort(request.TransactionId);
        }

        public async Task Prepare(PrepareRequest request)
        {
            Status status = Status.Ok;

            // release the lock
            if (!ExitLockOnPrepare(request.TransactionId, request.TimeStamp))
            {
                status = Status.BrokenLock;
            }
            else
            {
                MergeClock(request.TimeStamp);

                // validate access counts
                if (this.events.Count != request.AccessCount.Writes
                    || this.readCount != request.AccessCount.Reads)
                {
                    Rollback();

                    status = Status.ValidationFailed;
                }
            }

            // abort if there were issues
            if (status != Status.Ok)
            {
                if (request is CommitRequest || request.TransactionManager == null)
                {
                    // tell TA to abort
                    throw new OrleansTransactionCommitException(status);
                }
                else
                {
                    // tell TM to abort
                    await request.TransactionManager.HandleOneWay(new PreparedMessage()
                    {
                        Participant = transactionalResource,
                        Status = status,
                        TimeStamp = request.TimeStamp
                    });
                    return;
                }
            }

            // take the list of events out, and reset the read count
            List<TOperation> events = null;
            if (this.events.Count > 0)
            {
                events = this.events;
                this.events = new List<TOperation>();
            }
            readCount = 0;

            if (request.TransactionManager == null)
            {
                // case 1 --------- it is a read-only transaction
                var promise = new TaskCompletionSource<Status>(TaskCreationOptions.RunContinuationsAsynchronously);

                commitQueue.Add(new ReadEntry<TOperation>()
                {
                    Promise = promise,
                    TimeStamp = request.TimeStamp,
                    Events = null
                });
                storageWorker.Notify();

                var result = await promise.Task;

                ExitLockAtEnd(request.TimeStamp);

                if (result != Status.Ok)
                    throw new OrleansTransactionCommitException(result);
            }

            else if (request is CommitRequest crequest)
            {
                // case 2 ---------we are the TM

                var promise = new TaskCompletionSource<Status>(TaskCreationOptions.RunContinuationsAsynchronously);

                var localEntry = new LocalCommitEntry<TOperation>()
                {
                    TimeStamp = crequest.TimeStamp,
                    Events = events,
                    Promise = promise,
                    WaitCount = crequest.TotalParticipants - 1,
                    WaitingSince = DateTime.UtcNow,
                    WriteParticipants = crequest.WriteParticipants
                };

                commitQueue.Add(localEntry);

                // process prepared messages received ahead of time
                if (unprocessedPreparedMessages != null
                    && unprocessedPreparedMessages.TryGetValue(crequest.TimeStamp, out var info))
                {
                    if (info.Status == Status.Ok)
                    {
                        localEntry.WaitCount -= info.Count;
                    }
                    else
                    {
                        AbortCommits(info.Status, commitQueue.Count - 1);
                    }
                    unprocessedPreparedMessages.Remove(crequest.TimeStamp);
                }

                storageWorker.Notify();

                var result = await promise.Task;

                ExitLockAtEnd(crequest.TimeStamp);

                if (result != Status.Ok)
                    throw new OrleansTransactionCommitException(result);
            }
            else
            {
                // case 3 ---------we are not the TM 

                var remoteEntry = new RemoteCommitEntry<TOperation>()
                {
                    TimeStamp = request.TimeStamp,
                    Events = events,
                    TransactionManager = request.TransactionManager,
                    LastSent = null,
                    PrepareIsPersisted = false
                };

                commitQueue.Add(remoteEntry);

                bool behindRemoteEntryBySameTM =
                    commitQueue.Count >= 2
                    && commitQueue[commitQueue.Count - 2] is RemoteCommitEntry<TOperation> rce
                    && rce.TransactionManager.Equals(request.TransactionManager);

                if (events != null)
                {
                    QueueStorageEvent(new StorageModel2<TState, TOperation>.PrepareEvent()
                    {
                        Events = events,
                        TimeStamp = request.TimeStamp,
                        TransactionManager = request.TransactionManager
                    });
                }
                else
                {
                    QueueStorageEvent(new StorageModel2<TState, TOperation>.ReadEvent()
                    {
                        TimeStamp = request.TimeStamp,
                    });
                }

                QueuePostStorageEvent(() =>
                {
                    if (logger.IsVerbose2)
                    {
                        logger.Verbose2($"{logIdentity} prepared {remoteEntry.TimeStamp:o}");
                    }

                    remoteEntry.PrepareIsPersisted = true;

                    if (behindRemoteEntryBySameTM)
                    {
                        // can send prepared message immediately after persisting prepare record
                        remoteEntry.TransactionManager.HandleOneWay(new PreparedMessage()
                        {
                            TimeStamp = remoteEntry.TimeStamp,
                            Participant = transactionalResource,
                            Status = Status.Ok
                        });
                        remoteEntry.LastSent = DateTime.UtcNow;
                    }
                });

                storageWorker.Notify();
            }
        }


        public void Prepared(PreparedMessage message)
        {
            var pos = commitQueue.Find(message.TimeStamp);

            if (pos != -1)
            {
                var localEntry = (LocalCommitEntry<TOperation>)commitQueue[pos];

                if (message.Status == Status.Ok)
                {
                    localEntry.WaitCount--;

                    storageWorker.Notify();
                }
                else
                {
                    AbortCommits(message.Status, pos);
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
            var pos = commitQueue.Find(request.TimeStamp);

            if (pos == -1)
                return; // must have already been removed

            var remoteEntry = (RemoteCommitEntry<TOperation>)commitQueue[pos];

            // setting this field makes this entry ready for batching

            remoteEntry.ConfirmationResponsePromise = new TaskCompletionSource<Status>();

            storageWorker.Notify();

            // now we wait for the batch to finish

            var result = await remoteEntry.ConfirmationResponsePromise.Task;

            ExitLockAtEnd(request.TimeStamp);

            if (result != Status.Ok)
            {
                throw new OrleansException($"could not confirm: {result}");
            }
        }

        public void Cancel(CancelMessage request)
        {
            // find in queue
            var pos = commitQueue.Find(request.TimeStamp);

            if (pos == -1)
                return; // must have already been removed

            AbortCommits(request.Status, pos);

            ExitLockAtEnd(request.TimeStamp);

            QueueStorageEvent(new StorageModel2<TState, TOperation>.CancelledEvent()
            {
                TimeStamp = request.TimeStamp
            });

            storageWorker.Notify();
        }

        public void Ping(PingMessage message)
        {
            if (commitQueue.Find(message.TimeStamp) != -1)
            {
                // no need to take action now - the transaction is still
                // in the commit queue and its status is not yet determined.
                // confirmation or cancellation will be sent after committing or aborting.

                return;
            }

            var cr = storageModel.CommitRecords.Find(r => r.TimeStamp == message.TimeStamp);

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
                    TimeStamp = message.TimeStamp,
                    Status = Status.PresumedAbort,
                });
            }
        }


        private void RunConfirmationTask(StorageModel2<TState, TOperation>.CommitEvent cr)
        {
            if (!collectionTasks.ContainsKey(cr.TimeStamp))
            {
                collectionTasks.Add(cr.TimeStamp, ConfirmationTask(cr));
            }
        }

        private async Task ConfirmationTask(StorageModel2<TState, TOperation>.CommitEvent cr)
        {
            try
            {
                var tasks = new List<Task>();

                var request = new ConfirmRequest() { TimeStamp = cr.TimeStamp };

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
                    TimeStamp = cr.TimeStamp
                });

                collectionTasks.Remove(cr.TimeStamp);

                storageWorker.Notify();
            }
            catch (Exception e)
            {
                // we are giving up for now.
                // if pinged or reloaded from storage, we'll try again.
                logger.Warn(333, "Could not notify/collect:", e);
            }
            finally
            {
                collectionTasks.Remove(cr.TimeStamp);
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
            this.logIdentity = transactionalResource.ToShortString();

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

                        this.customStorage = customStorageFactory.Create<TState, TOperation>();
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
            public int UpdateCount { get; set; }

            public DateTime StableVersion { get; set; }

            public DateTime TimeStamp { get; set; }

            public Dictionary<DateTime, PrepareRecord> PrepareRecords { get; set; }

            public DateTime CommitLowerBound { get; set; }

            public Dictionary<DateTime, StorageModel2<TState, TOperation>.CommitEvent> CommitRecords { get; set; }
        }

        private string eTag;

        private MetaData metaData;

        private struct EventId
        {
            public DateTime TimeStamp { get; private set; }
            public int WriteNumber { get; private set; }

            public EventId(string source)
            {
                try
                {
                    var pos = source.IndexOf('#');
                    TimeStamp = DateTime.Parse(source.Substring(0, pos));
                    WriteNumber = int.Parse(source.Substring(pos + 1));
                }
                catch (Exception e)
                {
                    throw new FormatException($"cannot parse {nameof(EventId)}: {source}", e);
                }
            }

            public static string ToString(DateTime timeStamp, int WriteNumber)
            {
                return $"{timeStamp:o}#{WriteNumber}";
            }
        }

        public struct PrepareRecord
        {
            public ITransactionalResource TransactionManager { get; set; }
            public int EventCount { get; set; }
        }

        public async Task<KeyValuePair<int, StorageModel2<TState, TOperation>>> ReadStateFromStorage()
        {
            if (logger.IsVerbose)
                logger.Verbose($"{logIdentity} Load");

            var result = await this.customStorage.Load();

            if (string.IsNullOrEmpty(result.JsonMetaData))
            {
                // did not exist in storage yet
                metaData = new MetaData()
                {
                    UpdateCount = 0,
                    StableVersion = default(DateTime),
                    TimeStamp = default(DateTime),
                    PrepareRecords = new Dictionary<DateTime, PrepareRecord>(),
                    CommitRecords = new Dictionary<DateTime, StorageModel2<TState, TOperation>.CommitEvent>()
                };
            }
            else
            {
                metaData = JsonConvert.DeserializeObject<MetaData>(result.JsonMetaData, serializerSettings);
            }

            eTag = result.ETag;

            var model = new StorageModel2<TState, TOperation>()
            {
                StableState = result.StableState,
                StableVersion = metaData.StableVersion,
                TimeStamp = metaData.TimeStamp,
                PrepareRecords = new List<StorageModel2<TState, TOperation>.PrepareEvent>()
            };

            // populate prepare records
            StorageModel2<TState, TOperation>.PrepareEvent cur = null;
            foreach (var kvp in result.PreparedEvents)
            {
                var id = new EventId(kvp.Key);
                if (id.WriteNumber == 0)
                {
                    var info = metaData.PrepareRecords[id.TimeStamp];
                    cur = new StorageModel2<TState, TOperation>.PrepareEvent()
                    {
                        Events = new List<TOperation>(info.EventCount),
                        TimeStamp = id.TimeStamp,
                        TransactionManager = info.TransactionManager
                    };
                    model.PrepareRecords.Add(cur);
                }
                cur.Events.Add(kvp.Value);
            }

            return new KeyValuePair<int, StorageModel2<TState, TOperation>>(metaData.UpdateCount, model);
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<StorageModel2<TState, TOperation>.IEvent> updates, int expectedversion)
        {
            if (expectedversion != metaData.UpdateCount)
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
                    metaData.PrepareRecords.Add(prepareEvent.TimeStamp, new PrepareRecord()
                    {
                        TransactionManager = prepareEvent.TransactionManager,
                        EventCount = prepareEvent.Events.Count
                    });
                    for (int i = 0; i < prepareEvent.Events.Count; i++)
                    {
                        prepares.Add(EventId.ToString(prepareEvent.TimeStamp, i), prepareEvent.Events[i]);
                    }
                }
                else if (e is StorageModel2<TState, TOperation>.ConfirmedEvent confirmedEvent)
                {
                    confirm++;

                    // only applies if prepare record has not been removed already
                    if (metaData.PrepareRecords.TryGetValue(confirmedEvent.TimeStamp, out var r))
                    {
                        metaData.PrepareRecords.Remove(confirmedEvent.TimeStamp);
                        for (int i = 0; i < r.EventCount; i++)
                        {
                            confirms.Add(EventId.ToString(confirmedEvent.TimeStamp, i));
                        }
                        metaData.StableVersion = confirmedEvent.TimeStamp;
                    }
                }
                else if (e is StorageModel2<TState, TOperation>.CancelledEvent cancelledEvent)
                {
                    cancel++;

                    // only applies if prepare record has not been removed already
                    if (metaData.PrepareRecords.TryGetValue(cancelledEvent.TimeStamp, out var r))
                    {
                        metaData.PrepareRecords.Remove(cancelledEvent.TimeStamp);
                        for (int i = 0; i < r.EventCount; i++)
                        {
                            var key = EventId.ToString(cancelledEvent.TimeStamp, i);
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

                    metaData.CommitRecords[commitEvent.TimeStamp] = commitEvent;
                }
                else if (e is StorageModel2<TState, TOperation>.CollectEvent collectEvent)
                {
                    collect++;

                    metaData.CommitRecords.Remove(collectEvent.TimeStamp);
                }
            }
            metaData.UpdateCount += updates.Count;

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

        static JsonSerializerSettings serializerSettings = new JsonSerializerSettings() { TypeNameHandling = TypeNameHandling.Auto };

        #endregion
    }


}
