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
        Task<TReturn> SerializableComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)] //TODO
        Task<TReturn> AtomicComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> CausalComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings);

    }
}
