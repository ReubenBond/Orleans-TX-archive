using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations
{
    public abstract class Operation<TReturn>
    {
        /// <summary>
        /// Invokes this operation, and returns a value asynchronusly.
        /// </summary>
        /// <returns></returns>
        public abstract Task<TReturn> Invoke();

        /// <summary>
        /// If true, all sub-operations of this operation commit atomically like a single operation.
        /// </summary>
        public abstract bool IsTransactional { get; }
    }
}
