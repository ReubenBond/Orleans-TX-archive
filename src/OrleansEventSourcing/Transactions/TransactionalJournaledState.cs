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

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TEvent">A common base class for the events</typeparam>
    /// </summary>
    public class TransactionalJournaledState<TState, TEvent> :
        ILogViewAdaptorHost<StorageModel<TState, TEvent>,
            StorageModel<TState, TEvent>.IEvent>,
        ITransactionalResource,
        ITransactionalJournaledState<TState, TEvent>,
        IConfigurableTransactionalJournaledState,
        IGrainBinder,
        ICustomStorageInterface<StorageModel<TState, TEvent>,
            StorageModel<TState, TEvent>.IEvent>

        where TState : class, new()
        where TEvent : class
    {
        private readonly IServiceProvider serviceProvider;
        private readonly IProtocolServicesFactory protocolServicesFactory;
        private readonly ITransactionAgent transactionAgent;

        private ILogConsistencyProtocolServices protocolServices;
        private TransactionalJournaledStateConfiguration config;
        private ITransactionalResource transactionalResource;
        private Grain grain;
        private Logger logger;
        private string logIdentity;

        // cached state 
        private TState cachedCurrentState;



        // the lock used for 2-phase locking concurrency control
        private long? currentTransaction;
        private SemaphoreSlim waitList = new SemaphoreSlim(1);
        private Task lockBreakerTask;

        // operations belonging to current unprepared transaction
        private List<TEvent> events = new List<TEvent>();


        private async Task EnterLock(long transactionId)
        {
            if (currentTransaction != transactionId)
            {
                await waitList.WaitAsync();

                currentTransaction = transactionId;

                if (lockBreakerTask == null)
                    lockBreakerTask = LockBreaker();
            }
        }

        private bool ExitLock(long transactionId)
        {
            if (currentTransaction == transactionId)
            {
                currentTransaction = null;

                events = new List<TEvent>();

                waitList.Release();

                return true;
            }
            else
            {
                return false;
            }
        }

        private void BreakLockIfTransactionIsAborted()
        {
            var cur = currentTransaction;

            if (cur != null && transactionAgent.IsAborted(cur.Value))
            {
                ExitLock(cur.Value);
            }
        }

        private async Task LockBreaker()
        {
            while(currentTransaction != null)
            {
                await Task.Delay(TimeSpan.FromSeconds(30));

                BreakLockIfTransactionIsAborted();                       
            }

            lockBreakerTask = null;
        }

        // the log view adaptor we use for persisting the state & metadata for this transactional grain
        // it uses lower-layer LState and LEvent types
        private ILogViewAdaptor<StorageModel<TState, TEvent>, StorageModel<TState, TEvent>.IEvent> storageAdaptor;

        /// <summary>
        /// Construct a TransactionalJournaledStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalJournaledState(
            IServiceProvider serviceProvider,
            ITransactionAgent transactionAgent,
            IProtocolServicesFactory protocolServicesFactory
            )
        {
            this.serviceProvider = serviceProvider;
            this.protocolServicesFactory = protocolServicesFactory;
            this.transactionAgent = transactionAgent;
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

                var changes = tentativeStorageView.PreparationRecords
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
            if (@event == null) throw new ArgumentNullException("event");

            var info = TransactionContext.GetTransactionInfo();

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.TransactionId);
            }

            Restore(); // remove updates by transactions that have already aborted

            await EnterLock(info.TransactionId);

            if (logger.IsVerbose2) logger.Verbose2("{0} StartWrite {1}", logIdentity, info);

            RecordAccess(info, true);
                
            // add to list of events by this transaction
            events.Add(@event);
 
            // update the cached state
            UpdateCachedCurrentState(@event);

            if (logger.IsVerbose2) logger.Verbose2("{0} EndWrite {1} {2}", logIdentity, 
                TransactionalResourceVersion.Create(info.TransactionId, events.Count + 1), info);
        }

         /// <summary>
        /// Read the current state.
        /// </summary>
        public async Task<TState> GetState()
        {
            var info = TransactionContext.GetTransactionInfo();
 
            Restore(); // remove updates by transactions that have already aborted

            if (info.IsReadOnly)
            {
                return ReadSnapshot(info);
            }

            await EnterLock(info.TransactionId);

            if (logger.IsVerbose2) logger.Verbose2("{0} StartRead {1}", logIdentity, info);

            RecordAccess(info, false);

            if (logger.IsVerbose2)
            {
                logger.Verbose2("{0} EndRead {1} {2}", logIdentity,
                     events.Count == 0 ? storageAdaptor.TentativeView.TentativeVersion
                     : TransactionalResourceVersion.Create(info.TransactionId, events.Count), info);
            }

            return GetCachedCurrentState();
        }

        private void RecordAccess(TransactionInfo info, bool isWrite)
        {
            var view = storageAdaptor.TentativeView;
            if (events.Count > 0)
            {
                // we are reading our own write
                var currentVersion = TransactionalResourceVersion.Create(info.TransactionId, events.Count);
                info.RecordRead(transactionalResource, currentVersion, info.Timestamp, false);
                if (isWrite)
                    info.RecordWrite(transactionalResource, currentVersion, info.Timestamp, false);
            }
            else
            {
                var w = view.LastPreparedWrite;

                if (w == null)
                {
                    // we are reading the stable version
                    info.RecordRead(transactionalResource, view.StableVersion, view.StableTimestamp, false);
                    if (isWrite)
                        info.RecordWrite(transactionalResource, view.StableVersion, view.StableTimestamp, false);
                }
                else
                {
                    // we are reading a prepared version
                    var currentVersion = TransactionalResourceVersion.Create(w.TransactionId, w.Events.Count);
                    info.RecordRead(transactionalResource, currentVersion, w.Timestamp, true);
                    if (isWrite)
                        info.RecordWrite(transactionalResource, currentVersion, w.Timestamp, true);
                }
            }
        }

        private TState ReadSnapshot(TransactionInfo info)
        {
            var tentativeStorageView = storageAdaptor.TentativeView;

            // first, check if the current version is the one we need. This is the most common case.
            if (info.Timestamp >= tentativeStorageView.TentativeTimestamp)
            {
                return GetCachedCurrentState();
            }

            // next, check if we can recover the version by forwarding from the current stable state
            if (info.Timestamp > tentativeStorageView.StableTimestamp)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = tentativeStorageView.PreparationRecords
                    .Where(r => r.Timestamp <= info.Timestamp)
                    .SelectMany(r => r.Events)
                    .ToList();

                return ConstructVersion(tentativeStorageView.StableState, changesSinceStable);
            }

            // last straw, maybe we can forwarding from the last confirmed stable state
            var confirmedStorageView = storageAdaptor.ConfirmedView;
            if (info.Timestamp > confirmedStorageView.StableTimestamp)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = confirmedStorageView.PreparationRecords
                    .Where(r => r.Timestamp <= info.Timestamp)
                    .SelectMany(r => r.Events)
                    .ToList();

                return ConstructVersion(confirmedStorageView.StableState, changesSinceStable);
            }

            // sorry, we can no longer get ahold of this version.
            throw new OrleansTransactionVersionDeletedException(info.TransactionId);
        }

        #endregion

        #region transaction management

        /// <summary>
        /// Check with the transaction agent and rollback all events belonging to aborted transactions.
        /// Also, remove the lock if it belongs to an aborted transaction.
        /// </summary>
        private void Restore()
        {
            var agent = transactionAgent;

            var toCancel = storageAdaptor.TentativeView.PreparationRecords
                .Where(pr => agent.IsAborted(pr.TransactionId))
                .Select(pr => pr.TransactionId)
                .Select(id =>
                     new StorageModel<TState, TEvent>.CancelledEvent()
                     {
                         TransactionId = id
                     })
                .ToList();

            if (toCancel.Count() > 0)
            {
                storageAdaptor.SubmitRange(toCancel);

                // cached state is now invalid. We'll just throw it away and reconstruct when needed.
                InvalidateCachedCurrentState();
            }

            BreakLockIfTransactionIsAborted();
        }

        /// <inheritdoc/>
        public async Task<bool> Prepare(long transactionId, TransactionalResourceVersion? writeVersion, TransactionalResourceVersion? readVersion, DateTime timestamp)
        {

            if (logger.IsVerbose2) logger.Verbose2("{0} StartPrepare {1} writeVersion={2} readVersion={3}", logIdentity, transactionId, writeVersion, readVersion);

            // create a preparation record
            var prepareEvent = new StorageModel<TState, TEvent>.PrepareEvent()
            {
                TransactionId = transactionId,
                Events = events,
                Timestamp = timestamp
            };

            // release the lock
            if (!ExitLock(transactionId))
            {
                // the lock was lost due to multiple activations. Prepare must fail.
                LogPreparationFailure(transactionId, "lost lock");
                return false;
            }

            // validate write version
            if (prepareEvent.Events.Count != (writeVersion.HasValue ? writeVersion.Value.WriteNumber : 0))
            {
                LogPreparationFailure(transactionId, "lost some writes");
                return false;
            }

            // append to storage, wait for confirmation 
            var success = await storageAdaptor.TryAppend(prepareEvent);

            // if we lost a race to storage, we must have duplicate activations. Prepare must fail.
            if (!success)
            {
                InvalidateCachedCurrentState();
                LogPreparationFailure(transactionId, "storage conflict");
                return false;
            }

            if (logger.IsVerbose2) logger.Verbose2("{0} EndPrepare {1} writeVersion={2} readVersion={3}", logIdentity, transactionId, writeVersion, readVersion);

            return true;
        }


        private void LogPreparationFailure(long transactionId, string description)
        {
            if (logger.IsVerbose) logger.Verbose("{0} EndPrepare {1} FAILED: {2}", logIdentity, transactionId, description);
        }

        /// <inheritdoc/>
        public async Task Abort(long transactionId)
        {
            if (logger.IsVerbose2) logger.Verbose2("{0} StartAbort {1}", logIdentity, transactionId);

            // get a list of changes that are not confirmed to have been cancelled
            var preparationRecords = storageAdaptor.ConfirmedView.PreparationRecords;

            int pos = preparationRecords.Count - 1;

            while (pos >= 0 && preparationRecords[pos].TransactionId != transactionId)
                pos--;

            if (pos >= 0)
            {
                InvalidateCachedCurrentState();

                var toCancel = preparationRecords.GetRange(pos, preparationRecords.Count - pos)
                    .Select(r => new StorageModel<TState, TEvent>.CancelledEvent()
                    {
                        TransactionId = r.TransactionId
                    })
                   .ToList();

                var success = await storageAdaptor.TryAppendRange(toCancel);

                if (!success)
                {
                    // someone else wrote to storage and beat us to it, e.g. duplicate grain. Fail and rely on retry.
                    throw new OrleansException("transactional storage abort notification failed due to conflict");
                }
            }

            if (logger.IsVerbose2) logger.Verbose2("{0} EndAbort {1}", logIdentity, transactionId);
        }

        /// <inheritdoc/>
        public async Task Commit(long transactionId)
        {
            if (logger.IsVerbose2) logger.Verbose2("{0} StartCommit {1}", logIdentity, transactionId);

            // get a list of changes that are not confirmed to have been cancelled
            var preparationRecords = storageAdaptor.ConfirmedView.PreparationRecords;

            int pos = 0;

            while (pos < preparationRecords.Count && preparationRecords[pos].TransactionId != transactionId)
                pos++;

            if (pos < preparationRecords.Count) 
            {
                var toConfirm = preparationRecords.GetRange(0, pos + 1)
               .Select(r => new StorageModel<TState, TEvent>.ConfirmedEvent()
               {
                   TransactionId = r.TransactionId
               })
               .ToList();

                var success = await storageAdaptor.TryAppendRange(toConfirm);

                if (!success)
                {
                    // someone else wrote to storage and beat us to it, e.g. duplicate grain. Fail and rely on retry.
                    throw new OrleansException("transactional storage commit notification failed due to conflict");
                }
            }

            if (logger.IsVerbose2) logger.Verbose2("{0} EndCommit {1}", logIdentity, transactionId);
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

            // get log consistency provider
            ILogConsistencyProvider logConsistencyProvider = string.IsNullOrWhiteSpace(config.LogConsistencyProviderName)
                ? serviceProvider.GetRequiredService<ILogConsistencyProvider>()
                : serviceProvider.GetServiceByKey<string, ILogConsistencyProvider>(config.LogConsistencyProviderName);

            // get storage provider if needed
            IStorageProvider storageProvider = null;
            if (logConsistencyProvider.UsesStorageProvider)
            {
                storageProvider = string.IsNullOrWhiteSpace(this.config.StorageProviderName)
                   ? serviceProvider.GetRequiredService<IStorageProvider>()
                    : serviceProvider.GetServiceByKey<string, IStorageProvider>(this.config.StorageProviderName);
            }

            // create the protocol services
            // TODO: hook these services up so messages can actually be sent and received
            protocolServices = protocolServicesFactory.Create(containerGrain, logger.GetSubLogger("Adaptor"), logIdentity);

            // create the adaptor
            storageAdaptor = logConsistencyProvider.MakeLogViewAdaptor<StorageModel<TState, TEvent>, StorageModel<TState, TEvent>.IEvent>(
                this,
                new StorageModel<TState, TEvent>(),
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

        private string StoredName()
        {
            // TODO: Improve naming.  FullName includes assembly names and versions if type is generic. - jbragg
            return $"{this.grain.GetType().FullName}-{config.StateName}";
        }

        public bool Equals(ITransactionalResource other)
        {
            return transactionalResource.Equals(other);
        }

        public override string ToString()
        {
            return $"{grain}.{this.config.StateName}";
        }

        #endregion

        #region adaptor plumbing

        /// <summary>
        /// called by adaptor to update view of storage
        /// </summary>
        /// <param name="view">log view</param>
        /// <param name="entry">log entry</param>
        void ILogViewAdaptorHost<StorageModel<TState, TEvent>,
            StorageModel<TState, TEvent>.IEvent>.UpdateView(StorageModel<TState, TEvent> view, StorageModel<TState, TEvent>.IEvent entry)
        {
            entry.Apply(view, ApplyUserTransitionFunction);
        }

 
        /// <summary>
        /// called by adaptor on state change. 
        /// </summary>
        void ILogViewAdaptorHost<StorageModel<TState, TEvent>, StorageModel<TState, TEvent>.IEvent>.OnViewChanged(bool tentative, bool confirmed)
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

            public string StableVersion { get; set; }

            public DateTime StableTimestamp { get; set; }

            public DateTime LastPrepared { get; set; }
        }

        private string eTag;

        private MetaData metaData;

        private string ToStringKey(DateTime dt, TransactionalResourceVersion tv)
        {
            return $"{tv}:{dt:o}";
        }
        private void FromStringKey(string text, out DateTime dt, out TransactionalResourceVersion tv)
        {
            var pos = text.IndexOf(':');
            tv = TransactionalResourceVersion.Parse(text.Substring(0, pos));
            dt = DateTime.Parse(text.Substring(pos + 1));
        }

        public async Task<KeyValuePair<int, StorageModel<TState, TEvent>>> ReadStateFromStorage()
        {
            // get storage handle - for now this is just the grain object
            var handle = grain as ICustomTransactionalStorage<TState, TEvent>;

            var result = await handle.Load();

            if (string.IsNullOrEmpty(result.JsonMetaData))
            {
                // did not exist in storage yet
                metaData = new MetaData()
                {
                    LastPrepared = default(DateTime),
                    StableVersion = default(TransactionalResourceVersion).ToString(),
                    UpdateCount = 0
                };
            }
            else
            {
                metaData = JsonConvert.DeserializeObject<MetaData>(result.JsonMetaData);
            }

            eTag = result.ETag;

            var preparationRecords = result.PreparedEvents
                .Select(kvp =>
                {
                    FromStringKey(kvp.Key, out var timestamp, out var version);
                    return new
                    {
                        Id = version.TransactionId,
                        WriteNumber = version.WriteNumber,
                        Timestamp = timestamp,
                        Event = kvp.Value
                    };
                })
                .GroupBy(x => x.Id)
                .Select(x =>   
                new StorageModel<TState, TEvent>.PrepareEvent()
                {
                    TransactionId = x.Key,
                    Timestamp = x.First().Timestamp,
                    Events = x.OrderBy(y => y.WriteNumber).Select(y => y.Event).ToList()
                })
                .ToList();

            return new KeyValuePair<int, StorageModel<TState, TEvent>>
                (metaData.UpdateCount, new StorageModel<TState, TEvent>()
                { 
                    StableState = result.StableState,
                    StableVersion = TransactionalResourceVersion.Parse(metaData.StableVersion),
                    StableTimestamp = metaData.StableTimestamp,
                    LastPrepared = metaData.LastPrepared,
                    PreparationRecords = preparationRecords
                });
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<StorageModel<TState, TEvent>.IEvent> updates, int expectedversion)
        {
            // get storage handle - for now this is just the grain object
            var handle = grain as ICustomTransactionalStorage<TState, TEvent>;

            if (expectedversion != metaData.UpdateCount)
            {
                // somehow we got out of sync with storage
                return false;
            }

            var inStorage = storageAdaptor.ConfirmedView.PreparationRecords
                .ToDictionary(r => r.TransactionId);

            var canceledTransactions = updates
                .Select(u => u as StorageModel<TState, TEvent>.CancelledEvent)
                .Where(u => u != null)
                .Select(u => u.TransactionId)
                .ToHashSet();

            // assemble the batches
            Dictionary<string, TEvent> prepare = new Dictionary<string, TEvent>();
            List<string> confirm = new List<string>();
            HashSet<string> cancel = new HashSet<string>();

            foreach (var e in updates)
            {
                if (e is StorageModel<TState, TEvent>.PrepareEvent prepareEvent)
                {
                   if (prepareEvent.Timestamp > metaData.LastPrepared)
                         metaData.LastPrepared = prepareEvent.Timestamp;

                    if (!canceledTransactions.Contains(prepareEvent.TransactionId))
                    {
                        for (int i = 0; i < prepareEvent.Events.Count; i++)
                        {
                            var evt = prepareEvent.Events[i];
                            var version = TransactionalResourceVersion.Create(prepareEvent.TransactionId, i + 1);
                            var key = ToStringKey(prepareEvent.Timestamp, version);
                            prepare.Add(key, evt);
                        }
                    }
                }
                else if (e is StorageModel<TState, TEvent>.ConfirmedEvent confirmEvent)
                {
                    // create an individual key for each event in the transaction
                    if (inStorage.TryGetValue(confirmEvent.TransactionId, out var r))
                    {
                        for (int i = 0; i < r.Events.Count; i++)
                        {
                            var evt = r.Events[i];
                            var version = TransactionalResourceVersion.Create(r.TransactionId, i + 1);
                            var key = ToStringKey(r.Timestamp, version);
                            confirm.Add(key);
                        }
                    }
                
                }
                else if (e is StorageModel<TState, TEvent>.CancelledEvent cancelEvent)
                {
                    // create an individual key for each event in the transaction
                    if (inStorage.TryGetValue(cancelEvent.TransactionId, out var r))
                    {
                        for (int i = 0; i < r.Events.Count; i++)
                        {
                            var evt = r.Events[i];
                            var version = TransactionalResourceVersion.Create(r.TransactionId, i + 1);
                            var key = ToStringKey(r.Timestamp, version);
                            cancel.Add(key);
                        }
                    }
                }
            }
            metaData.UpdateCount += updates.Count;

            // write to storage
            try
            {
                eTag = await handle.UpdateStorage(eTag, JsonConvert.SerializeObject(metaData), prepare, confirm, cancel);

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


        #endregion

    }
}
