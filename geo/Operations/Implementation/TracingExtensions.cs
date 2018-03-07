using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{

    /// <summary>
    /// Extensions to help tracing of operations
    /// </summary>
    public static class TracingExtensions
    {
        public static string TargetName<TState>(this IStorageOperation<TState> op, Settings settings)
        {
            var partitionKey = ImplementationSelector.GetPartitionKey(settings, op);
            return $"{partitionKey}/{typeof(TState).Name}/{op.Key}";
        }

    }
}
