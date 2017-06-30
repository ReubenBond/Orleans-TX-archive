using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations.Implementation;

namespace GeoBenchmarks.Operations
{
    /// <summary>
    /// An operation that reads from a storage record.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    /// <typeparam name="TReturn">The type of the return value.</typeparam>
    public interface IReadOperation<TState, TReturn> : IStorageOperation<TReturn>
    {
        /// <summary>
        /// The definition of the read operation.
        /// </summary>
        /// <param name="state">The state from which to read.</param>
        /// <returns>The result of the read operation.</returns>
        TReturn Execute(TState state);
    }
}
