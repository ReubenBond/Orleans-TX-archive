using Orleans.EventSourcing.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal class BucketSemantics : IOperationSemantics<PartitionState, IStorageOperation>
    {
        public void Apply(PartitionState container, IStorageOperation @event)
        {
            dynamic s = container;
            dynamic e = @event;
            s.Apply(e);
        }

        public TResult Apply<TResult>(PartitionState container, IStorageOperation @event)
        {
            dynamic s = container;
            dynamic e = @event;
            return (TResult)s.Apply(e);
        }

        public bool AreIndependent(IStorageOperation op1, IStorageOperation op2)
        {
            return op1.CommutesWith(op2);
        }

        public static IOperationSemantics<PartitionState, IStorageOperation> Instance = new BucketSemantics();

    }


}
