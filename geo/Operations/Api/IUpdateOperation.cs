using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Operations.Implementation;

namespace GeoBenchmarks.Operations
{
    public interface IUpdateOperation
    {

    }

    /// <summary>
    /// An operation that reads and updates a storage record.
    /// </summary>
    /// <typeparam name="TState">The type of the storage record.</typeparam>
    public interface IUpdateOperation<TState> : IUpdateOperation, IStorageOperation<TState>
    {
        /// <summary>
        /// The definition of the update operation.
        /// </summary>
        /// <param name="state">The state to update.</param>
        void Execute(TState state);
    }


}
