using Orleans;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Operations.Implementation
{
    [StatelessWorker]
    [Reentrant]
    public class GenericCoordinatorGrain : Grain, ICoordinatorGrain
    {
        public Task<TReturn> NonTransactionally<TReturn>(IComposedOperation<TReturn> op, Settings settings)
        {
            var context = new Context()
            {
                GrainFactory = GrainFactory,
                IsClient = false,
                Settings = settings
            };

            return op.Execute(context);
        }

        public Task<TReturn> Transactionally<TReturn>(IComposedOperation<TReturn> op, Settings settings)
        {
            var context = new Context()
            {
                GrainFactory = GrainFactory,
                IsClient = false,
                Settings = settings
            };
           
            return op.Execute(context);
        }
    }
}
