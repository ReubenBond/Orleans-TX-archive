
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{

    /// <summary>
    /// An operation that targets a storage record.
    /// </summary>
    public interface IStorageOperation : IOperation
    {
        /// <summary>
        /// The key used to locate the storage record
        /// </summary>
        string Key { get; }
    }

    /// <summary>
    /// An operation that targets a typed storage record.
    /// </summary>
    public interface IStorageOperation<T> : IStorageOperation
    {      
    }
}
