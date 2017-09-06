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

namespace GeoBenchmarks.Operations.Implementation
{
    [StatelessWorker]
    [Reentrant]
    public class GenericCoordinatorGrain : Grain, ICoordinatorGrain
    {
        private Logger logger;
        private int id;
        private static int counter;
        private static Stopwatch clock;

        public override Task OnActivateAsync()
        {
            logger = GetLogger("Operations");
            id = Interlocked.Increment(ref counter);
            return base.OnActivateAsync();
        }

        private static double ReadClock()
        {
            if (clock == null)
            {
                (clock = new Stopwatch()).Start();
            }
            return clock.Elapsed.TotalMilliseconds;
        }

        public Task<TReturn> CausalComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Causal, op, settings) : Perform(ExecutionMode.Causal, op, settings);
        }

        public Task<TReturn> AtomicComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Atomic, op, settings) : Perform(ExecutionMode.Atomic, op, settings);
        }

        public Task<TReturn> SerializableComposition<TReturn>(IComposedOperation<TReturn> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Serializable, op, settings) : Perform(ExecutionMode.Serializable, op, settings);
        }

        public Task<TReturn> Perform<TReturn>(ExecutionMode mode, IComposedOperation<TReturn> op, Settings settings)
        {
            var context = new Context()
            {
                GrainFactory = GrainFactory,
                IsClient = false,
                CurrentMode = mode,
                Settings = settings
            };

            return op.Execute(context);
        }

        public async Task<TReturn> PerformLogged<TReturn>(ExecutionMode mode, IComposedOperation<TReturn> op, Settings settings)
        {
            logger.Verbose($"{settings.TraceContext} Composed-{mode} c{id} Start {op.GetType().Name}");
            double starttime = ReadClock();


            var context = new Context()
            {
                GrainFactory = GrainFactory,
                IsClient = false,
                CurrentMode = mode,
                Settings = settings
            };

            var result = await op.Execute(context);

            var endtime = ReadClock();
            logger.Verbose($"{settings.TraceContext} Composed-{mode} c{id} End {op.GetType().Name} elapsed={endtime - starttime:f2}");

            return result;
        }
    }

}