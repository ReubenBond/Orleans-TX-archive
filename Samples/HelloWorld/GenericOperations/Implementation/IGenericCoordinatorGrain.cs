using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    public interface IGenericCoordinatorGrain : IGrainWithIntegerKey
    {
        [Transaction(TransactionOption.Required)]
        Task<TReturn> Transactionally<TReturn>(ComposedOperation<TReturn> op);

        [Transaction(TransactionOption.NotSupported)]
        Task<TReturn> NonTransactionally<TReturn>(ComposedOperation<TReturn> op);

    }
}
