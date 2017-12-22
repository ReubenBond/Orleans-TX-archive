using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace Orleans.EventSourcing.Transactions
{
    /// <summary>
    /// A general storage interface for transactional grains or facets.
    /// </summary>
    /// <typeparam name="S">The type of the grain or facet state</typeparam>
    /// <typeparam name="E">A base type for all updates to the grain or facet</typeparam>
    public interface ICustomTransactionalStorage<S, E>  
        where S : class, new()
    {
        /// <summary>
        /// Initialize storage
        /// </summary>
        Task Initialize(Grain grain, string stateName, Action<S, E> applicationFunction);

        /// <summary>Load state, events, and metadata from storage </summary>
        Task<TransactionalStorageLoadResponse<S, E>> Load();

        /// <summary>
        /// Update storage to reflect preparation, confirmation, and cancellation of updates, and updated metadata.
        /// The keys appearing in prepare, confirm, and cancel are always disjoint.
        /// </summary>
        /// <param name="expectedETag">if this does not match the actual e-tag, throws <see cref="EtagViolationException"/></param>
        /// <param name="jsonMetaData">a string containing json data</param>
        /// <param name="prepare">A collection of events to prepare, and a key for each</param>
        /// <param name="confirm">A sequence of keys for updates to confirm, in that order</param>
        /// <param name="cancel">A collection of keys for updates to cancel</param>
        /// <returns>the new e-tag.</returns>
        Task<string> UpdateStorage(
            string expectedETag, 
            string jsonMetaData,
            Dictionary<string, E> prepare, 
            List<string> confirm, 
            HashSet<string> cancel);
    }

    public interface ICustomTransactionalStorageFactory
    {
        ICustomTransactionalStorage<S, E> Create<S, E>(string tracePrefix) where S : class, new();

        ITransactionalStateStorage<S> CreateState<S>(string tracePrefix) where S : class, new();
    }

    /// <summary>
    /// The data returned from the transactional storage upon load. 
    /// </summary>
    /// <typeparam name="S">The type of the grain or facet state</typeparam>
    /// <typeparam name="E">A base type for all updates to the grain or facet</typeparam>
    [Serializable]
    public class TransactionalStorageLoadResponse<S, E>
         where S : class, new()
    {
        /// <summary> The stable state. Includes all confirmed updates. </summary>
        public S StableState { get; set; }

        /// <summary> The collection of prepared, but not yet confirmed or cancelled updates. </summary>
        public Dictionary<string, E> PreparedEvents { get; set; }

        /// <summary> A string containing metadata for the transaction algorithm, in json format. </summary>
        public string JsonMetaData { get; set; }

        /// <summary> The current e-tag. </summary>
        public string ETag { get; set; }
    }


    /// <summary> Exception thrown if e-tag does not match. </summary>
    /// <para>This exception is caught by the log-consistency adaptor, triggering a re-load from
    /// storage and adding info to the log. It is not passed on to the application layer. </para>
    [Serializable]
    public class EtagViolationException : Storage.InconsistentStateException
    {
        /// <summary>
        /// Construct an EtagViolationException.
        /// </summary>
        public EtagViolationException()
        { }

        /// <summary>
        /// Construct an EtagViolationException with optional extra information.
        /// This information appears in the log messages.
        /// </summary>
        public EtagViolationException(
            string errorMsg,
            string storedEtag,
            string currentEtag,
            Exception storageException) 
            : base(errorMsg, storedEtag, currentEtag, storageException)
        { }

#if !NETSTANDARD
        protected EtagViolationException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
#endif
    }

}
