using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Transactions;

namespace UnitTests.GrainInterfaces
{
    public interface ISimpleTransactionalGrain : ITransactionalGrain
    {
        Task Add(int n);
        Task<int> Get();
    }

    public interface ITransactionCoordinatorGrain : IGrain
    {
        [Transaction(TransactionRequirement.RequiresNew)]
        Task MultiGrainTransaction(List<ISimpleTransactionalGrain> grains, int numberToAdd);

        [Transaction(TransactionRequirement.RequiresNew)]
        Task OrphanCallTransaction(ISimpleTransactionalGrain grain);

        [Transaction(TransactionRequirement.RequiresNew)]
        Task ExceptionThrowingTransaction(ISimpleTransactionalGrain grain);
    }
}
