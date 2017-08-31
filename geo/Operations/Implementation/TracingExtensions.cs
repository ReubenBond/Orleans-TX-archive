using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{

    /// <summary>
    /// Extensions to help tracing of operations
    /// </summary>
    public static class TracingExtensions
    {
        public static string TargetName<TState>(this IStorageOperation<TState> op, Settings settings)
        {
            if (settings.Bucketer != null && settings.Bucketer.UseBucketFor<TState>(op.Key, out var bucket))
                return $"{typeof(TState).Name}/{bucket}/{op.Key}";
            else
                return $"{typeof(TState).Name}/{op.Key}";
        }

    }
}
