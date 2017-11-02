using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    public interface IQueueGrain
    {
        /// <summary>
        /// Enqueue an operation as part of the current transaction.
        /// </summary>
        Task Enqueue(IOperation op, Settings settings);

    }
}
