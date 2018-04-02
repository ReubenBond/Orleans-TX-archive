using Orleans;
using Orleans.Concurrency;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    [StatelessWorker]
    [Reentrant]
    public class StatelessCoordinatorGrain : Grain, IStatelessCoordinatorGrain
    {
        private Coordinator coordinator;
        private static int counter;

        public override Task OnActivateAsync()
        {
            coordinator = new Coordinator(GetLogger("Operations"),
                Interlocked.Increment(ref counter).ToString(), GrainFactory, this);
            return base.OnActivateAsync();
        }

        public Task<Result<TResult>> CausalComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.CausalComposition(op, settings);
        }

        public Task<Result<TResult>> AtomicComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.AtomicComposition(op, settings);
        }

        public Task<Result<TResult>> SerializableComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return coordinator.SerializableComposition(op, settings);
        }

    }

}