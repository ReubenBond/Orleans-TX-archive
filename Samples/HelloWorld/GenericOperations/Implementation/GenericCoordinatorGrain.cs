using Orleans;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    [StatelessWorker]
    public class GenericCoordinatorGrain : Grain, IGenericCoordinatorGrain
    {
        public Task<TReturn> NonTransactionally<TReturn>(ComposedOperation<TReturn> op)
        {
            StaticHelper.SetGrainFactory(GrainFactory);
            return op.Execute();
        }

        public Task<TReturn> Transactionally<TReturn>(ComposedOperation<TReturn> op)
        {
            StaticHelper.SetGrainFactory(GrainFactory);
            return op.Execute();
        }
    }
}
