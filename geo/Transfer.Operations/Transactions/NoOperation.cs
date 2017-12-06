using GeoBenchmarks.Operations;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Transfer.Operations.Bank
{
    /// <summary>
    /// An operation that does nothing.
    /// </summary>
    [Serializable, Immutable]
    public class NoOperation : IComposedOperation<int>
    {
        /// <summary>
        /// The desired transactional guarantees.
        /// </summary>
        public ExecutionMode RequiredMode { get; set; }


        public Task<int> Execute(IContext context)
        {
            return Task.FromResult(0);
        }
    }
}
