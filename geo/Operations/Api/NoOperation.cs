using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations
{
    [Serializable, Immutable]
    public class NoOperation : IOperation
    {
        public static readonly NoOperation Instance = new NoOperation();
    }

    [Serializable, Immutable]
    public class ConstantOperation<TResult> : IOperation
    {
        public TResult Result { get; set; }
    }
}
