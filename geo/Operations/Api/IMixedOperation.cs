using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations.Implementation;

namespace GeoBenchmarks.Operations
{
    /// <summary>
    /// An operation that reads and updates a storage record, and returns a value.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    /// <typeparam name="TReturn">The type of the return value.</typeparam>
    public interface IMixedOperation<TState, TReturn> : IQueueableOperation, IStorageOperation<TState>
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        /// <returns>The return value for this operation.</returns>    
        TReturn Execute(TState state);
    }
}
