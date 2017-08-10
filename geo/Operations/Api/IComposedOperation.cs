using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations.Implementation;

namespace GeoBenchmarks.Operations
{
    public interface IComposedUpdateOperation : IUpdateOperation
    {
        /// <summary>
        /// The definition of this operation. May perform zero or more other operations.
        /// </summary>
        /// <param name="context">The context. Provides Perform method for executing operations.</param>
        Task Execute(IContext context);

        /// <summary>
        /// If true, all sub-operations of this operation are guaranteed to commit like a single operation, at some point between call and return. 
        /// If false, sub-operations commit independently, and atomicity is not guaranteed. 
        /// </summary>
        bool IsTransactional { get; }
    }

    public interface IComposedOperation<TReturn>
    {
        /// <summary>
        /// The definition of this operation. May perform zero or more other operations.
        /// </summary>
        /// <param name="context">The context. Provides Perform method for executing operations.</param>
        Task<TReturn> Execute(IContext context);

        /// <summary>
        /// If true, all sub-operations of this operation are guaranteed to commit like a single operation, at some point between call and return. 
        /// If false, sub-operations commit independently, and atomicity is not guaranteed. 
        /// </summary>
        bool IsTransactional { get; }
    }
}
