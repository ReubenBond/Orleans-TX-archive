
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    /// <summary>
    /// An operation that targets a storage record.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record</typeparam>
    public interface IStorageOperation<TState> : IOperation
    {
        /// <summary>
        /// The key used to locate the storage record
        /// </summary>
        string Key { get; }
    }

}
