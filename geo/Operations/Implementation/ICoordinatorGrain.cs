using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    public interface ICoordinatorGrain : IGrainWithIntegerKey
    {
        [Transaction(TransactionOption.Required)]
        Task<TResult> SerializableComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)] //TODO
        Task<TResult> AtomicComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TResult> CausalComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

    }
}
