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

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TEvent">A common base class for the events</typeparam>
    /// </summary>
    public class TransactionalJournaledState2<TState, TEvent> :
        ILogViewAdaptorHost<StorageModel2<TState, TEvent>,
            StorageModel2<TState, TEvent>.IEvent>,
        ITransactionalResource,
        ITransactionalJournaledState2<TState, TEvent>,
        IConfigurableTransactionalJournaledState,
        IGrainBinder,
        ICustomStorageInterface<StorageModel2<TState, TEvent>, StorageModel2<TState, TEvent>.IEvent>

        where TState : class, new()
        where TEvent : class
    {
        private readonly IServiceProvider serviceProvider;
        private readonly IProtocolServicesFactory protocolServicesFactory;

        private ILogConsistencyProtocolServices protocolServices;
        private TransactionalJournaledStateConfiguration config;
        private ITransactionalResource transactionalResource;
        private ICustomTransactionalStorage<TState, TEvent> customStorage;
        private Grain grain;
        private Logger logger;
        private string logIdentity;

        private TimeSpan DependencyPromiseTimeout => Debugger.IsAttached ? TimeSpan.FromMinutes(30) : TimeSpan.FromSeconds(20);
        private TimeSpan LockTimeout => Debugger.IsAttached ? TimeSpan.FromMinutes(30) : TimeSpan.FromSeconds(20);
        private static TimeSpan RaiseLowerBoundDelay => TimeSpan.FromSeconds(15);

        // promises for prepare calls waiting on transactions they depend on
        private Dictionary<DateTime, TaskCompletionSource<bool>> promises = new Dictionary<DateTime, TaskCompletionSource<bool>>();

        // cached state 
        private TState cachedCurrentState;

        // the lock used for 2-phase locking concurrency control
        private Guid? currentTransaction;
        private MutexWithTimestampQueue waitList;
        //private SemaphoreSlim waitList = new SemaphoreSlim(1);
        private Task lockBreakerTask;

        // operations belonging to current unprepared transaction
        private List<TEvent> events = new List<TEvent>();
        private int readCount;

        // queue of transactions waiting to acquire the lock

        private async Task EnterLock(Guid transactionId, DateTime timeStamp)
        {
            if (currentTransaction != transactionId)
            {
                await waitList.WaitAsync(transactionId, timeStamp);

                currentTransaction = transactionId;

                if (lockBreakerTask == null)
                    lockBreakerTask = LockBreaker();
            }
        }



        private bool ExitLock(Guid transactionId)
        {
            if (currentTransaction == transactionId)
            {
                currentTransaction = null;

                waitList.Release();

                return true;
            }
            else
            {
                return false;
            }
        }

        private async Task LockBreaker()
        {
            while (currentTransaction != null)
            {
                await Task.Delay(LockTimeout);

                var cur = currentTransaction;

                if (cur != null)
                {
                    ExitLock(cur.Value);

                    Rollback();
                }
            }

            lockBreakerTask = null;
        }

        private void Rollback()
        {
            if (events.Count > 0)
            {
                InvalidateCachedCurrentState();
                events.Clear();
            }
            readCount = 0;
        }


        // the log view adaptor we use for persisting the state & metadata for this participant
        private ILogViewAdaptor<StorageModel2<TState, TEvent>, StorageModel2<TState, TEvent>.IEvent> storageAdaptor;

        /// <summary>
        /// Construct a TransactionalJournaledStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalJournaledState2(
            IServiceProvider serviceProvider,
            IProtocolServicesFactory protocolServicesFactory
            )
        {
            this.serviceProvider = serviceProvider;
            this.protocolServicesFactory = protocolServicesFactory;
        }

        public void Configure(TransactionalJournaledStateConfiguration configuration)
        {
            config = configuration;
        }

        private TState GetCachedCurrentState()
        {
            if (cachedCurrentState == null)
            {
                var tentativeStorageView = storageAdaptor.TentativeView;

                var changes = tentativeStorageView.PrepareRecords
                      .SelectMany(r => r.Events) // use all the prepared events
                      .Concat(events) // plus the events done by the current transaction, if any
                      .ToList();

                cachedCurrentState = ConstructVersion(tentativeStorageView.StableState, changes);
            }
            return cachedCurrentState;
        }

        private void InvalidateCachedCurrentState()
        {
            cachedCurrentState = null;
        }

        private void UpdateCachedCurrentState(TEvent @event)
        {
            if (cachedCurrentState != null)
            {
                ApplyUserTransitionFunction(cachedCurrentState, @event);
            }
        }



        private TState ConstructVersion(TState from, List<TEvent> changes)
        {
            if (changes.Count == 0)
            {
                return from;
            }

            var copy = (TState)protocolServices.SerializationManager.DeepCopy(from);

            foreach (var c in changes)
            {
                ApplyUserTransitionFunction(copy, c);
            }

            return copy;
        }

        // wrap user application function in try-catch block that logs exception
        private void ApplyUserTransitionFunction(TState state, TEvent @event)
        {
            try
            {
                ApplicationFunction(state, @event);
            }
            catch (Exception e)
            {
                protocolServices.CaughtUserCodeException(nameof(ApplicationFunction), nameof(ApplyUserTransitionFunction), e);
            }
        }

        #region user operations

        /// <inheritdoc/>
        public Action<TState, TEvent> ApplicationFunction { get; set; } = DefaultApplicationFunction;

        private static void DefaultApplicationFunction(TState state, TEvent @event)
        {
            dynamic s = state;
            dynamic e = @event;
            s.Apply(e);
        }

        /// <inheritdoc/>
        public async Task RaiseEvent(TEvent @event)
        {
            if (@event == null) throw new ArgumentNullException(nameof(@event));

            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} StartWrite {info}");

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.Id);
            }

            await EnterLock(info.TransactionId, info.TimeStamp);

            var writeNumber = events.Count + 1;

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} DoWrite #{writeNumber} {info}");

            info.RecordWrite(transactionalResource, storageAdaptor.TentativeView.TimeStamp);

            // add to list of events by this transaction
            events.Add(@event);

            // update the cached state
            UpdateCachedCurrentState(@event);

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} EndWrite #{writeNumber} {info}");
        }

        /// <summary>
        /// Read the current state.
        /// </summary>
        public async Task<TState> GetState()
        {
            var info = (TransactionInfo2)TransactionContext.GetTransactionInfo();

            if (info.IsReadOnly)
            {
                return ReadSnapshot(info);
            }

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} StartRead {info}");

            await EnterLock(info.TransactionId, info.TimeStamp);

            readCount++;

            if (logger.IsVerbose2) logger.Verbose2($"{logIdentity} DoRead {info}");

            info.RecordRead(transactionalResource, storageAdaptor.TentativeView.TimeStamp);

            if (logger.IsVerbose2)
            {
                logger.Verbose2("{0} EndRead {1} {2}", logIdentity,
                     events.Count == 0 ? storageAdaptor.TentativeView.TentativeVersion.ToString()
                     : $"#{events.Count}", info);
            }

            return GetCachedCurrentState();
        }

        private TState ReadSnapshot(TransactionInfo2 info)
        {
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
                    .SelectMany(r => r.Events)
                    .ToList();

                return ConstructVersion(tentativeStorageView.StableState, changesSinceStable);
            }

            // last straw, maybe we can forwarding from the last confirmed stable state
            var confirmedStorageView = storageAdaptor.ConfirmedView;
            if (info.TimeStamp > confirmedStorageView.StableVersion)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = confirmedStorageView.PrepareRecords
                    .Where(r => r.TimeStamp <= info.TimeStamp)
                    .SelectMany(r => r.Events)
                    .ToList();

                return ConstructVersion(confirmedStorageView.StableState, changesSinceStable);
            }

            // sorry, we can no longer get ahold of this version.
            throw new OrleansTransactionVersionDeletedException(info.TimeStamp.ToString());
        }
        #endregion

        #region transaction management

        public async Task<object> Handle(object call)
        {
            if (logger.IsVerbose2)
            {
                logger.Verbose2($"{logIdentity} Start{call}");

                try
                {
                    var response = await Dispatch(call);

                    if (response == null)
                    {
                        logger.Verbose2($"{logIdentity} End{call} ok");
                    }
                    else
                    {
                        logger.Verbose2($"{logIdentity} End{call} {response}");
                    }

                    return response;
                }
                catch (Exception e)
                {
                    logger.Verbose2($"{logIdentity} End{call} exception: {e}");
                    throw e;
                }
            }
            else
            {
                return await Dispatch(call);
            }
        }

        private async Task<object> Dispatch(object call)
        {
            // post-execution phase requests for participants
            if (call is AbortRequest r0)
            {
                Abort(r0);
                return null;
            }
            if (call is PrepareRequest r1)
            {
                await Prepare(r1);
                return null;
            }

            // post-commit phase requests for participants
            else if (call is ConfirmRequest r2)
            {
                await Confirm(r2);
                return null;
            }
            else if (call is CancelRequest r3)
            {
                await Cancel(r3);
                return null;
            }

            // requests for TM
            else if (call is CommitRequest r4)
            {
                await Commit(r4);
                return null;
            }
            else if (call is PingRequest r5)
            {
                return Ping(r5);
            }

            throw new InvalidOperationException();
        }

        /// <summary>
        /// called on activation, and after storage conflicts.
        /// </summary>
        private void Restore()
        {
            // current cached state may be stale
            InvalidateCachedCurrentState();

            // abort anyone who is waiting for dependent transactions to commit
            foreach (var kvp in promises)
            {
                kvp.Value.TrySetException(new OrleansPrepareFailedException(kvp.Key.ToString(), "storage conflict"));
            }
            promises.Clear();

            // resume processes that ensure eventual notification and collection
            ResumeFromRecords();
        }

        private void ResumeFromRecords()
        {
            // TODO 
            // the resumptions here should not just be done once
            // but these may need to be resumed many times, e.g. in some loop
            // yet probably also monitored for repeated failure and elevated / circuit breaker

            foreach (var pr in storageAdaptor.TentativeView.PrepareRecords)
            {
                PingTheTM(pr).Ignore();
            }

            foreach (var cr in storageAdaptor.TentativeView.CommitRecords)
            {
                NotifyAndCollect(cr).Ignore(); // TODO this should not be a one-shot but go into some slow loop
            }
        }

        private async Task PingTheTM(StorageModel2<TState, TEvent>.PrepareEvent pe)
        {
            var response = (PingResponse)await pe.TransactionManager.Handle(new PingRequest()
            {
                TimeStamp = pe.TimeStamp
            });

            if (response == PingResponse.IsAborted)
            {
                await Cancel(new CancelRequest() { TimeStamp = pe.TimeStamp });
            }
        }

        /// <summary>
        /// called for transactions that do not enter prepare phase
        /// </summary>
        private void Abort(AbortRequest request)
        {
            // release the lock
            if (!ExitLock(request.TransactionId))
            {
                // lock has already been released (by timeout, abort, or prepare)
                return;
            }

            // go back to state prior to when the transaction started
            Rollback();
        }

        public async Task Prepare(PrepareRequest request)
        {
            // release the lock
            if (!ExitLock(request.TransactionId))
            {
                // the lock was lost (by timeout or by duplicate activations)
                throw new OrleansPrepareFailedException(request.TransactionId.ToString(), "lost lock");
            }

            // validate access counts
            if (this.events.Count != request.AccessCount.Writes
                || this.readCount != request.AccessCount.Reads)
            {
                Rollback();
                throw new OrleansPrepareFailedException(request.TransactionId.ToString(), "lost some accesses");
            }

            // keep the list of events
            var events = this.events;
            this.events = new List<TEvent>();
            readCount = 0;

            // capture dependencies
            List<Task> dependencyPromises = null;
            StringBuilder sb = logger.IsVerbose2 ? new StringBuilder() : null;
            foreach (var pr in storageAdaptor.TentativeView.PrepareRecords)
            {
                if (dependencyPromises == null)
                    dependencyPromises = new List<Task>();
                dependencyPromises.Add(GetPromise(pr.TimeStamp).Task);
                sb?.Append($" {pr.TimeStamp:o}");
            }

            if (sb != null)
                logger.Verbose2($"{logIdentity} TakeDependencies ({dependencyPromises.Count}): {sb}");

            StorageModel2<TState, TEvent>.IEvent storageEvent;
            if (events.Count > 0)
            {
                // create a preparation record
                storageEvent = new StorageModel2<TState, TEvent>.PrepareEvent()
                {
                    Events = events,
                    TransactionManager = request.TransactionManager,
                    TimeStamp = request.TimeStamp
                };
            }
            else
            {
                // create a read-preparation record
                storageEvent = new StorageModel2<TState, TEvent>.ReadPrepareEvent()
                {
                    TimeStamp = request.TimeStamp
                };
            }
            // append to storage, wait for confirmation 
            var success = await storageAdaptor.TryAppend(storageEvent);

            // if we lost a race to storage, we must have duplicate activations. Prepare must fail.
            if (!success)
            {
                Restore();
                throw new OrleansPrepareFailedException(request.TransactionId.ToString(), "storage conflict");
            }

            // wait for dependent transactions
            if (dependencyPromises != null)
            {
                try
                {
                    await Task.WhenAll(dependencyPromises);
                }
                catch (Exception e)
                {
                    Cancel(new CancelRequest() { TimeStamp = request.TimeStamp }).Ignore();

                    throw new OrleansPrepareFailedException(request.TransactionId.ToString(), "dependent transaction failed", e);
                }
            }
        }

        private TaskCompletionSource<bool> GetPromise(DateTime timeStamp)
        {
            TaskCompletionSource<bool> result;

            if (!promises.TryGetValue(timeStamp, out result))
            {
                result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                promises[timeStamp] = result;

                // off critical path, start a timer that cancels the promise after it times out        
                TimeoutTask(timeStamp, result).Ignore();
            }

            return result;
        }

        private async Task TimeoutTask(DateTime timeStamp, TaskCompletionSource<bool> tcs)
        {
            await Task.Delay(DependencyPromiseTimeout);

            if (!tcs.Task.IsCompleted)
            {
                tcs.TrySetException(new OrleansTransactionTimeoutException(timeStamp.ToString()));
            }
        }

        public async Task Confirm(ConfirmRequest request)
        {
            // fulfill promise to release waiting dependents
            if (promises.TryGetValue(request.TimeStamp, out var tcs))
            {
                tcs.TrySetResult(true);
                promises.Remove(request.TimeStamp);
            }

            // append to storage, wait for confirmation 
            var success = await storageAdaptor.TryAppend(new StorageModel2<TState, TEvent>.ConfirmedEvent()
            {
                TimeStamp = request.TimeStamp
            });

            // we lost a race to storage, we must have duplicate activations. Prepare must fail.
            if (!success)
            {
                Restore();
                throw new InconsistentStateException("storage conflict");
            }
        }

        public async Task Cancel(CancelRequest request)
        {
            // fulfill promise to release waiting dependents
            if (promises.TryGetValue(request.TimeStamp, out var tcs))
            {
                tcs.TrySetException(new OrleansTransactionAbortedException(request.TimeStamp.ToString()));
                promises.Remove(request.TimeStamp);
            }

            // append to storage, wait for confirmation 
            var success = await storageAdaptor.TryAppend(new StorageModel2<TState, TEvent>.CancelledEvent()
            {
                TimeStamp = request.TimeStamp
            });

            // we lost a race to storage, we must have duplicate activations. Prepare must fail.
            if (!success)
            {
                Restore();
                throw new InconsistentStateException("storage conflict");
            }
        }

        public async Task Commit(CommitRequest request)
        {
            if (storageAdaptor.TentativeView.CommitLowerBound >= request.TimeStamp)
            {
                throw new OrleansTransactionAbortedException(request.TimeStamp.ToString(), "commit message was delayed past lower bound");
            }

            var commitrecord = new StorageModel2<TState, TEvent>.CommitEvent()
            {
                TimeStamp = request.TimeStamp,
                Participants = request.Participants
            };

            var success = await storageAdaptor.TryAppend(commitrecord);

            if (!success)
            {
                Restore();
                throw new InconsistentStateException("storage conflict");
            }

            // run phase 2 off the critical path
            NotifyAndCollect(commitrecord).Ignore();

            return;
        }

        private async Task NotifyAndCollect(StorageModel2<TState, TEvent>.CommitEvent cr)
        {
            var tasks = new List<Task>();

            foreach (var p in cr.Participants)
            {
                tasks.Add(p.Handle(new ConfirmRequest() { TimeStamp = cr.TimeStamp }));
            }

            await Task.WhenAll(tasks);

            // all prepare records have been removed from all participants. 
            // Now we can remove the commit record.

            var success = await storageAdaptor.TryAppend(new StorageModel2<TState, TEvent>.CollectEvent()
            {
                TimeStamp = cr.TimeStamp
            });

            if (!success)
            {
                Restore();
                throw new InconsistentStateException("storage conflict");
            }
        }

        public async Task<PingResponse> Ping(PingRequest request)
        {
            if (storageAdaptor.TentativeView.CommitRecords.FindIndex(cr => cr.TimeStamp == request.TimeStamp) != -1)
            {
                // we have a commit record, so we will send cancel in due time
                return PingResponse.None;
            }
            else
            {
                // we don't have a commit record but it could be in transit
                // so we must make sure we correctly arbit races

                if (storageAdaptor.ConfirmedView.CommitLowerBound >= request.TimeStamp)
                {
                    // we are sure it can not commit because commit lower bound is high enough to prevent it
                    return PingResponse.IsAborted;
                }

                // raising the commit lower bound can prevent pending transactions from committing so just wait a bit here
                await Task.Delay(RaiseLowerBoundDelay);

                var success = await storageAdaptor.TryAppend(new StorageModel2<TState, TEvent>.RaiseCommitLowerBoundEvent()
                {
                    CommitLowerBound = request.TimeStamp
                });

                if (!success)
                {
                    Restore();
                    throw new InconsistentStateException("storage conflict");
                }

                return PingResponse.IsAborted;
            }
        }

        #endregion

        #region facet plumbing

        /// <summary>
        /// Bind facet to grain
        /// </summary>
        public async Task BindAsync(Grain containerGrain)
        {
            this.grain = containerGrain;

            // bind extension to grain
            IProviderRuntime runtime = serviceProvider.GetRequiredService<IProviderRuntime>();
            Tuple<TransactionalExtension, ITransactionalExtension> boundExtension = await runtime.BindExtension<TransactionalExtension, ITransactionalExtension>(() => new TransactionalExtension());
            boundExtension.Item1.Register(config.StateName, this);
            this.transactionalResource = boundExtension.Item2.AsTransactionalResource(config.StateName);

            var loggerFactory = serviceProvider.GetRequiredService<Factory<string, Logger>>();
            this.logger = loggerFactory(grain.GetType().Name).GetSubLogger(config.StateName);
            this.logIdentity = transactionalResource.ToShortString();

            logger.Verbose2("{0} Bind {1} {2}", logIdentity, containerGrain, config.StateName);

            // setup custom storage
            if (!string.IsNullOrWhiteSpace(this.config.StorageName))
            {
                this.customStorage = serviceProvider.GetServiceByName<ICustomTransactionalStorage<TState, TEvent>>(
                        this.config.StorageName);
                // if not found, try to get a factory for it
                if (this.customStorage == null)
                {
                    var customStorageFactory = serviceProvider.GetServiceByName<ICustomTransactionalStorageFactory>(
                        this.config.StorageName);

                    if (customStorageFactory != null)
                    {
                        this.customStorage = customStorageFactory.Create<TState, TEvent>();
                    }
                }
            }
            if (this.customStorage != null)
            {
                await this.customStorage.Initialize(grain, config.StateName, ApplicationFunction);
            }

            // get log consistency provider
            string logConsistencyProviderName = !string.IsNullOrWhiteSpace(config.LogConsistencyProviderName)
                ? config.LogConsistencyProviderName
                : this.customStorage != null
                    ? TransactionalJournalingConstants.CustomStorageLogConsistencyProvider
                    : string.Empty;
            ILogConsistencyProvider logConsistencyProvider = string.IsNullOrWhiteSpace(logConsistencyProviderName)
                ? serviceProvider.GetRequiredService<ILogConsistencyProvider>()
                : serviceProvider.GetServiceByKey<string, ILogConsistencyProvider>(logConsistencyProviderName);

            // get storage provider if needed
            IStorageProvider storageProvider = null;
            if (logConsistencyProvider.UsesStorageProvider)
            {
                storageProvider = string.IsNullOrWhiteSpace(this.config.StorageName)
                   ? serviceProvider.GetRequiredService<IStorageProvider>()
                    : serviceProvider.GetServiceByKey<string, IStorageProvider>(this.config.StorageName);
            }

            // create the protocol services
            // TODO: hook these services up so messages can actually be sent and received
            protocolServices = protocolServicesFactory.Create(containerGrain, logger.GetSubLogger("Adaptor"), logIdentity);

            // create the adaptor
            storageAdaptor = logConsistencyProvider.MakeLogViewAdaptor<StorageModel2<TState, TEvent>, StorageModel2<TState, TEvent>.IEvent>(
                this,
                new StorageModel2<TState, TEvent>(),
                grain.GetType().FullName,
                storageProvider,
                protocolServices
            );

            await storageAdaptor.PreOnActivate();

            // read current contents of storage
            await storageAdaptor.Synchronize();

            Restore();

            await storageAdaptor.PostOnActivate();
        }

        public bool Equals(ITransactionalResource other)
        {
            return transactionalResource.Equals(other);
        }

        public override string ToString()
        {
            return $"{grain}.{this.config.StateName}";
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

        #region adaptor plumbing

        /// <summary>
        /// called by adaptor to update view of storage
        /// </summary>
        /// <param name="view">log view</param>
        /// <param name="entry">log entry</param>
        void ILogViewAdaptorHost<StorageModel2<TState, TEvent>, StorageModel2<TState, TEvent>.IEvent>
            .UpdateView(StorageModel2<TState, TEvent> view, StorageModel2<TState, TEvent>.IEvent entry)
        {
            entry.Apply(view, ApplyUserTransitionFunction);
        }

        /// <summary>
        /// called by adaptor on state change. 
        /// </summary>
        void ILogViewAdaptorHost<StorageModel2<TState, TEvent>, StorageModel2<TState, TEvent>.IEvent>
            .OnViewChanged(bool tentative, bool confirmed)
        {
            // currently we ignore all notifications... 
            // we will possibly revisit when designing geo-replicated transaction algorithms
        }

        /// <summary>
        /// called by adaptor on connection issues. 
        /// </summary>
        void IConnectionIssueListener.OnConnectionIssue(ConnectionIssue connectionIssue)
        {
            // forward to grain if grain is a listener
            (grain as IConnectionIssueListener)?.OnConnectionIssue(connectionIssue);
        }

        /// <summary>
        /// called by adaptor when a connection issue is resolved. 
        /// </summary>
        void IConnectionIssueListener.OnConnectionIssueResolved(ConnectionIssue connectionIssue)
        {
            // forward to grain if grain is a listener
            (grain as IConnectionIssueListener)?.OnConnectionIssueResolved(connectionIssue);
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

            public Dictionary<DateTime, StorageModel2<TState, TEvent>.CommitEvent> CommitRecords { get; set; }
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

        public async Task<KeyValuePair<int, StorageModel2<TState, TEvent>>> ReadStateFromStorage()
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
                    CommitLowerBound = default(DateTime),
                    CommitRecords = new Dictionary<DateTime, StorageModel2<TState, TEvent>.CommitEvent>()
                };
            }
            else
            {
                metaData = JsonConvert.DeserializeObject<MetaData>(result.JsonMetaData, serializerSettings);
            }

            eTag = result.ETag;

            var model = new StorageModel2<TState, TEvent>()
            {
                StableState = result.StableState,
                StableVersion = metaData.StableVersion,
                TimeStamp = metaData.TimeStamp,
                CommitLowerBound = metaData.CommitLowerBound,
                PrepareRecords = new List<StorageModel2<TState, TEvent>.PrepareEvent>()
            };

            // populate prepare records
            StorageModel2<TState, TEvent>.PrepareEvent cur = null;
            foreach (var kvp in result.PreparedEvents)
            {
                var id = new EventId(kvp.Key);
                if (id.WriteNumber == 0)
                {
                    var info = metaData.PrepareRecords[id.TimeStamp];
                    cur = new StorageModel2<TState, TEvent>.PrepareEvent()
                    {
                        Events = new List<TEvent>(info.EventCount),
                        TimeStamp = id.TimeStamp,
                        TransactionManager = info.TransactionManager
                    };
                    model.PrepareRecords.Add(cur);
                }
                cur.Events.Add(kvp.Value);
            }

            return new KeyValuePair<int, StorageModel2<TState, TEvent>>(metaData.UpdateCount, model);
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<StorageModel2<TState, TEvent>.IEvent> updates, int expectedversion)
        {
            if (expectedversion != metaData.UpdateCount)
            {
                // somehow we got out of sync with storage
                return false;
            }

            // assemble the batches
            Dictionary<string, TEvent> prepares = new Dictionary<string, TEvent>();
            List<string> confirms = new List<string>();
            HashSet<string> cancels = new HashSet<string>();

            foreach (var e in updates)
            {

                if (e is StorageModel2<TState, TEvent>.ReadPrepareEvent readPrepareEvent)
                {
                    if (metaData.TimeStamp < readPrepareEvent.TimeStamp)
                        metaData.TimeStamp = readPrepareEvent.TimeStamp;
                }
                else if (e is StorageModel2<TState, TEvent>.PrepareEvent prepareEvent)
                {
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
                else if (e is StorageModel2<TState, TEvent>.ConfirmedEvent confirmedEvent)
                {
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
                else if (e is StorageModel2<TState, TEvent>.CancelledEvent cancelledEvent)
                {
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
                else if (e is StorageModel2<TState, TEvent>.CommitEvent commitEvent)
                {
                    metaData.CommitRecords[commitEvent.TimeStamp] = commitEvent;
                }
                else if (e is StorageModel2<TState, TEvent>.RaiseCommitLowerBoundEvent raiseCommitLowerBoundEvent)
                {
                    metaData.CommitLowerBound = raiseCommitLowerBoundEvent.CommitLowerBound;
                }
                else if (e is StorageModel2<TState, TEvent>.CollectEvent collectEvent)
                {
                    metaData.CommitRecords.Remove(collectEvent.TimeStamp);
                }
            }
            metaData.UpdateCount += updates.Count;

            if (logger.IsVerbose)
                logger.Verbose($"{logIdentity} Store batchsize: {updates.Count}");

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
