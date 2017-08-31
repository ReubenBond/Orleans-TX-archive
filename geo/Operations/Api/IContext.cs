using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    public interface IContext
    { 
        /// <summary>
        /// Perform a <see cref="IReadOperation{TState,TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TState, TReturn>(IReadOperation<TState, TReturn> operation);

        /// <summary>
        /// Perform a <see cref="IUpdateOperation{TState}"/>.
        /// </summary>
        Task Perform<TState>(IUpdateOperation<TState> operation);

        /// <summary>
        /// Perform a <see cref="IMixedOperation{TState,TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TState, TReturn>(IMixedOperation<TState, TReturn> operation);

        /// <summary>
        /// Perform a <see cref="IComposedOperation{TReturn}"/>.
        /// </summary>
        Task<TReturn> Perform<TReturn>(IComposedOperation<TReturn> operation);


        /// <summary>
        /// If true, requests issued by this context are traced
        /// </summary>
        bool TraceRequests { get; set; }

        /// <summary>
        /// A bucketer defines how to assign keys to buckets
        /// </summary>
        IBucketer Bucketer { get; set; }
    }
}
