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
using System.Reflection;

namespace Orleans.EventSourcing.Transactions
{

    /// <summary>
    /// Facet with event-sourced state
    /// that respects Orleans transaction semantics
    /// <typeparam name="TState">The type of the state</typeparam>
    /// <typeparam name="TEvent">A common base class for the events</typeparam>
    /// </summary>
    public class TransactionalJournaledState<TState, TEvent> :
        ILogViewAdaptorHost<StorageModel<TState, TEvent, TransactionalResourceVersion>,
            StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent>,
        ITransactionalResource,
        ITransactionalJournaledState<TState, TEvent>,
        IConfigurableTransactionalJournaledState,
        IGrainBinder,
        ICustomStorageInterface<StorageModel<TState, TEvent, TransactionalResourceVersion>,
            StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent>

        where TState : class, new()
        where TEvent : class
    {
        private readonly IServiceProvider serviceProvider;
        private readonly IGrainActivationContext grainActivationContext;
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

        // keep per-transaction information for preparation purposes
        private SortedDictionary<long, List<Task<bool>>> preparationTasks = new SortedDictionary<long, List<Task<bool>>>();

        // the log view adaptor we use for persisting the state & metadata for this transactional grain
        // it uses lower-layer LState and LEvent types
        private ILogViewAdaptor<StorageModel<TState, TEvent, TransactionalResourceVersion>, StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent> storageAdaptor;

        /// <summary>
        /// Construct a TransactionalJournaledStateFacet. All the arguments are injected.
        /// </summary>
        public TransactionalJournaledState(
            IServiceProvider serviceProvider,
            IGrainActivationContext grainActivationContext,
            ITransactionAgent transactionAgent,
            IProtocolServicesFactory protocolServicesFactory
            )
        {
            this.serviceProvider = serviceProvider;
            this.grainActivationContext = grainActivationContext;
            this.protocolServicesFactory = protocolServicesFactory;
            this.transactionAgent = transactionAgent;

            this.ConfigureFacet();
        }

        private void ConfigureFacet()
        {
            var parameter = FacetUtilities.BindToConstructorParameter(this.grainActivationContext, typeof(ITransactionalJournaledState<TState, TEvent>));

            // TODO: all of this can be simplified, no need for extra steps when configuring
            var attribute = parameter.GetCustomAttribute<TransactionalJournaledStateAttribute>();
            if (attribute != null)
            {
                var config = new TransactionalJournaledStateConfiguration(attribute.LogConsistencyProviderName, attribute.StorageProviderName, attribute.StateName ?? parameter.Name);
                this.Configure(config);
            }
            else
            {
                throw new InvalidOperationException($"Could not find {nameof(TransactionalJournaledStateAttribute)}");
            }

            this.grainActivationContext.SubscribeToActivation(() => this.BindAsync(this.grainActivationContext.GrainInstance), null);
        }

        public void Configure(TransactionalJournaledStateConfiguration configuration)
        {
            config = configuration;
        }

        private TState GetCachedCurrentState()
        {
            if (cachedCurrentState == null)
            {
                var current = storageAdaptor.TentativeView;
                cachedCurrentState = ReconstructVersion(current.StableState, current.TentativeChanges);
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

        private TState ReconstructVersion(TState from, IEnumerable<KeyValuePair<TransactionalResourceVersion, TEvent>> changes)
        {
            var copy = (TState)protocolServices.SerializationManager.DeepCopy(from);

            foreach (var change in changes)
                ApplyUserTransitionFunction(copy, change.Value);

            return copy;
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
        public void RaiseEvent(TEvent @event)
        {
            if (@event == null) throw new ArgumentNullException("event");

            var info = TransactionContext.GetTransactionInfo();

            if (logger.IsVerbose2) logger.Verbose2("{0} StartWrite {1}", logIdentity, info);

            if (info.IsReadOnly)
            {
                throw new OrleansReadOnlyViolatedException(info.TransactionId);
            }

            Restore(); // remove updates by transactions that have already aborted

            var state = storageAdaptor.TentativeView;
            var latestversion = state.HighestVersionWritten;

            // do not allow writes belonging to transactions older than highest read or write
            if (latestversion.TransactionId > info.TransactionId
                || state.HighestRead.TransactionId > info.TransactionId)
            {
                throw new OrleansTransactionWaitDieException(info.TransactionId);
            }

            // we must record this as a read because the system currently assumes all writes are preceded 
            // by a read
            TState readState;
            TransactionalResourceVersion readVersion;
            GetVersion(info, state, latestversion, out readState, out readVersion);
            info.RecordRead(transactionalResource, readVersion, state.StableVersion.TransactionId);


            TransactionalResourceVersion nextVersion = TransactionalResourceVersion.Create(info.TransactionId,
                              latestversion.TransactionId == info.TransactionId ? latestversion.WriteNumber + 1 : 1);

            // record write in transaction info
            info.RecordWrite(transactionalResource, latestversion, state.StableVersion.TransactionId);

            // get the list of preparation tasks for this transaction
            List<Task<bool>> tasks;
            if (!preparationTasks.TryGetValue(info.TransactionId, out tasks))
                tasks = preparationTasks[info.TransactionId] = new List<Task<bool>>();

            // immediately send the prepare event to storage - this saves us time on prepare later
            tasks.Add(storageAdaptor.TryAppend(new StorageModel<TState, TEvent, TransactionalResourceVersion>.PrepareEvent()
            {
                Version = nextVersion,
                Event = @event
            }));

            // update the cached state
            UpdateCachedCurrentState(@event);

            if (logger.IsVerbose2) logger.Verbose2("{0} EndWrite {1} {2}", logIdentity, nextVersion, info);
        }



        /// <summary>
        /// Find the appropriate version of the state to serve for this transaction.
        /// We enforce reads in transaction id order, hence we find the version written by the highest 
        /// transaction less than or equal to this one
        /// </summary>
        private void GetVersion(TransactionInfo info, StorageModel<TState,TEvent,TransactionalResourceVersion> current, TransactionalResourceVersion currentVersion, out TState readState, out TransactionalResourceVersion readVersion)
        {
            // first, check if the current version is the one we need. This is the most common case.
            if (info.TransactionId >= currentVersion.TransactionId)
            {
                readState = GetCachedCurrentState();
                readVersion = currentVersion;
                return;
            }

            // next, check if we can recover the version by forwarding from the current stable state
            if (info.TransactionId > current.StableVersion.TransactionId)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = current.TentativeChanges.Where(kvp => kvp.Key.TransactionId <= info.TransactionId).ToList();

                if (changesSinceStable.Count == 0)
                {
                    readState = current.StableState;
                    readVersion = current.StableVersion;
                    return;
                }
                else
                {
                    readState = ReconstructVersion(current.StableState, changesSinceStable);
                    readVersion = changesSinceStable.Last().Key;
                    return;
                }
            }

            // last straw, maybe we can forwarding from the last confirmed stable state
            var persisted = storageAdaptor.ConfirmedView;
            if (info.TransactionId > persisted.StableVersion.TransactionId)
            {
                // construct version by rolling forward from stable state
                var changesSinceStable = persisted.TentativeChanges.Where(kvp => kvp.Key.TransactionId <= info.TransactionId).ToList();

                if (changesSinceStable.Count == 0)
                {
                    readState = persisted.StableState;
                    readVersion = persisted.StableVersion;
                    return;
                }
                else
                {
                    readState = ReconstructVersion(persisted.StableState, changesSinceStable);
                    readVersion = changesSinceStable.Last().Key;
                    return;
                }
            }

            // sorry, we can no longer get ahold of this version.
            throw new OrleansTransactionVersionDeletedException(info.TransactionId);
        }



        /// <summary>
        /// Read the current state.
        /// </summary>
        public TState State
        {
            get
            {
                var info = TransactionContext.GetTransactionInfo();

                if (logger.IsVerbose2) logger.Verbose2("{0} StartRead {1}", logIdentity, info);

                Restore(); // remove updates by transactions that have already aborted

                var state = storageAdaptor.TentativeView;
                var latestversion = state.HighestVersionWritten;

                // retrieve a suitable version for reading
                TState readState;
                TransactionalResourceVersion readVersion;
                GetVersion(info, state, latestversion, out readState, out readVersion);

                // record the read in the transaction info
                info.RecordRead(transactionalResource, readVersion, storageAdaptor.TentativeView.StableVersion.TransactionId);

                if (!info.IsReadOnly)
                {
                    // get the list of preparation tasks for this transaction
                    List<Task<bool>> tasks;
                    if (!preparationTasks.TryGetValue(info.TransactionId, out tasks))
                        tasks = preparationTasks[info.TransactionId] = new List<Task<bool>>();

                    // record read for preparation if either nothing in flight, or if version higher than current
                    if (tasks.Count == 0
                        || storageAdaptor.TentativeView.HighestRead.TransactionId < info.TransactionId)
                    {
                        tasks.Add(storageAdaptor.TryAppend(new StorageModel<TState, TEvent, TransactionalResourceVersion>.ReadEvent()
                        {
                            ReadingTransaction = TransactionalResourceVersion.Create(info.TransactionId, 0)
                        }));
                    }
                }

                if (logger.IsVerbose2) logger.Verbose2("{0} EndRead {1} {2}", logIdentity, readVersion, info);

                return readState;
            }
        }


        #endregion

        #region transaction management

        /// <summary>
        /// Check with the transaction agent and rollback all events belonging to aborted transactions.
        /// Also, clean up prepare records that are garbage.
        /// </summary>
        private void Restore()
        {
            var agent = transactionAgent;

            var cancelledChanges = storageAdaptor.TentativeView.TentativeChanges.Keys
                .Where(version => agent.IsAborted(version.TransactionId))
                .ToList();

            if (cancelledChanges.Count() > 0)
            {
                storageAdaptor.SubmitRange(cancelledChanges.Select(version =>
                     new StorageModel<TState, TEvent, TransactionalResourceVersion>.CancelledEvent()
                     {
                         Version = version
                     }));

                // cached state is now invalid. We'll just throw it away and reconstruct when needed.
                cachedCurrentState = null;
            }

            var garbage = preparationTasks.TakeWhile(kvp => transactionAgent.IsAborted(kvp.Key)).ToList();

            foreach (var kvp in garbage)
                preparationTasks.Remove(kvp.Key);
        }

        /// <inheritdoc/>
        public async Task<bool> Prepare(long transactionId, TransactionalResourceVersion? writeVersion, TransactionalResourceVersion? readVersion)
        {

            if (logger.IsVerbose2) logger.Verbose2("{0} StartPrepare {1} writeVersion={2} readVersion={3}", logIdentity, transactionId, writeVersion, readVersion);

            // get the list of prepare tasks
            List<Task<bool>> tasks;
            if (!preparationTasks.TryGetValue(transactionId, out tasks) || tasks.Count == 0)
            {
                LogPreparationFailure(transactionId, "no prepare tasks");
                return false;
            }
            preparationTasks.Remove(transactionId);

            var state = storageAdaptor.TentativeView;

            //TODO: I think the validation below is possibly superfluous... it may already be covered
            // by our storage conflict detection

            // validate the write version
            if (writeVersion.HasValue)
            {
                // find all the writes by this transaction
                var writesByThisTx = state.TentativeChanges
                    .Where(kvp => kvp.Key.TransactionId == writeVersion.Value.TransactionId).ToArray();

                if (writesByThisTx.Length != writeVersion.Value.WriteNumber)
                {
                    LogPreparationFailure(transactionId, "lost some writes");
                    return false;  
                }

                for (int i = 0; i < writesByThisTx.Length; i++)
                    if (writesByThisTx[i].Key.WriteNumber != i + 1)
                    {
                        LogPreparationFailure(transactionId, "events have wrong write numbers");
                        return false;  
                    }
            }

            // validate the read version
            if (readVersion.HasValue)
            {
                // if this transaction only reads, it must have been recorded 
                // - because it freezes the read version
                if (state.HighestRead.TransactionId < readVersion.Value.TransactionId
                    && !writeVersion.HasValue)
                {
                    LogPreparationFailure(transactionId, "read was not recorded");
                    return false;
                }
            }

            // all the prepare tasks have already been sent.. we just need to wait for them
            await Task.WhenAll(tasks);

            // check if someone else has written to our storage (can happen with duplicate activations)
            if (tasks.Any(task => task.Result == false))
            {
                cachedCurrentState = null;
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
            var cancellations = storageAdaptor.ConfirmedView.TentativeChanges
                .Where(kvp => kvp.Key.TransactionId >= transactionId)
                .Select(kvp => new StorageModel<TState, TEvent, TransactionalResourceVersion>.CancelledEvent()
                {
                    Version = kvp.Key
                })
               .ToList();

            if (cancellations.Count == 0)
            {
                return;
            }

            var success = await storageAdaptor.TryAppendRange(cancellations);

            if (!success)
            {
                // someone else wrote to storage and beat us to it, e.g. duplicate grain. Fail and rely on retry.
                throw new OrleansException("transactional storage abort notification failed due to conflict");
            }

            if (logger.IsVerbose2) logger.Verbose2("{0} EndAbort {1}", logIdentity, transactionId);
        }

        /// <inheritdoc/>
        public async Task Commit(long transactionId)
        {
            if (logger.IsVerbose2) logger.Verbose2("{0} StartCommit {1}", logIdentity, transactionId);

            // get a list of changes that are not confirmed to have been committed
            var confirmations = storageAdaptor.ConfirmedView.TentativeChanges
               .Where(kvp => kvp.Key.TransactionId <= transactionId)
               .Select(kvp => new StorageModel<TState, TEvent, TransactionalResourceVersion>.ConfirmedEvent()
               {
                   Version = kvp.Key
               })
               .ToList();

            if (confirmations.Count == 0)
            {
                return;
            }

            var success = await storageAdaptor.TryAppendRange(confirmations);

            if (!success)
            {
                // someone else wrote to storage and beat us to it, e.g. duplicate grain. Fail and rely on retry.
                throw new OrleansException("transactional storage commit notification failed due to conflict");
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
            storageAdaptor = logConsistencyProvider.MakeLogViewAdaptor<StorageModel<TState, TEvent, TransactionalResourceVersion>, StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent>(
                this,
                new StorageModel<TState, TEvent, TransactionalResourceVersion>(),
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
        void ILogViewAdaptorHost<StorageModel<TState, TEvent, TransactionalResourceVersion>,
            StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent>.UpdateView(StorageModel<TState, TEvent, TransactionalResourceVersion> view, StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent entry)
        {
            entry.Apply(view, ApplyUserTransitionFunction);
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

        /// <summary>
        /// called by adaptor on state change. 
        /// </summary>
        void ILogViewAdaptorHost<StorageModel<TState, TEvent, TransactionalResourceVersion>, StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent>.OnViewChanged(bool tentative, bool confirmed)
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

            public long HighestRead { get; set; }
        }

        private string eTag;

        private MetaData metaData;

        public async Task<KeyValuePair<int, StorageModel<TState, TEvent, TransactionalResourceVersion>>> ReadStateFromStorage()
        {
            // get storage handle - for now this is just the grain object
            var handle = grain as ICustomTransactionalStorage<TState, TEvent>;

            var result = await handle.Load();

            if (string.IsNullOrEmpty(result.JsonMetaData))
            {
                // did not exist in storage yet
                metaData = new MetaData()
                {
                    HighestRead = 0,
                    StableVersion = default(TransactionalResourceVersion).ToString(),
                    UpdateCount = 0
                };
            }
            else
            {
                metaData = JsonConvert.DeserializeObject<MetaData>(result.JsonMetaData);
            }

            eTag = result.ETag;

            return new KeyValuePair<int, StorageModel<TState, TEvent, TransactionalResourceVersion>>
                (metaData.UpdateCount, new StorageModel<TState, TEvent, TransactionalResourceVersion>()
                { 
                    HighestRead = TransactionalResourceVersion.Create(metaData.HighestRead,0),
                    StableVersion = TransactionalResourceVersion.Parse(metaData.StableVersion),
                    StableState = result.StableState,
                    TentativeChanges = result.PreparedEvents.Select(kvp =>  new KeyValuePair<TransactionalResourceVersion, TEvent>(
                        TransactionalResourceVersion.Parse(kvp.Key), kvp.Value)).ToSortedDictionary()
                });
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<StorageModel<TState, TEvent, TransactionalResourceVersion>.IEvent> updates, int expectedversion)
        {
            // get storage handle - for now this is just the grain object
            var handle = grain as ICustomTransactionalStorage<TState, TEvent>;

            if (expectedversion != metaData.UpdateCount)
            {
                // somehow we got out of sync with storage
                return false;
            }

            var preparedUpdatesInStorage = storageAdaptor.ConfirmedView.TentativeChanges;

            // assemble the batches
            Dictionary<string, TEvent> prepare = new Dictionary<string, TEvent>();
            List<string> confirm = new List<string>();
            HashSet<string> cancel = new HashSet<string>();

            foreach (var e in updates)
            {
                var readEvent = e as StorageModel<TState, TEvent, TransactionalResourceVersion>.ReadEvent;
                var prepareEvent = e as StorageModel<TState, TEvent, TransactionalResourceVersion>.PrepareEvent;
                var confirmEvent = e as StorageModel<TState, TEvent, TransactionalResourceVersion>.ConfirmedEvent;
                var cancelEvent = e as StorageModel<TState, TEvent, TransactionalResourceVersion>.CancelledEvent;
                if (readEvent != null)
                {
                    if (readEvent.ReadingTransaction.TransactionId > metaData.HighestRead)
                        metaData.HighestRead = readEvent.ReadingTransaction.TransactionId;
                }
                else if (prepareEvent != null)
                {
                    prepare.Add(prepareEvent.Version.ToString(), prepareEvent.Event);
                }
                else if (confirmEvent != null)
                {
                    // filter duplicates that may be introduced by extra commit calls
                    if (preparedUpdatesInStorage.ContainsKey(confirmEvent.Version))
                    {
                        confirm.Add(confirmEvent.Version.ToString());
                    }
                }
                else if (cancelEvent != null)
                {
                    var key = cancelEvent.Version.ToString();
                    if (prepare.ContainsKey(key))
                    {
                        // cancel out without ever going to storage
                        prepare.Remove(key);
                    }
                    // filter duplicates that may be introduced by extra abort calls
                    else if (preparedUpdatesInStorage.ContainsKey(cancelEvent.Version))
                    {
                        cancel.Add(key);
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
