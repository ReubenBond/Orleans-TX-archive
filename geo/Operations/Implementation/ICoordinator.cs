using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    public interface ICoordinator : IGrainWithStringKey
    {
        [Transaction(TransactionOption.Required)]
        Task<Result<TResult>> SerializableComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)] //TODO
        Task<Result<TResult>> AtomicComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

        [Transaction(TransactionOption.NotSupported)]
        Task<Result<TResult>> CausalComposition<TResult>(IComposedOperation<TResult> op, Settings settings);

    }

    public struct Result<T>
    {
        public T Value;
        public int StorageOperationsCount;
        public int ComposedOperationsCount;
    }

}
