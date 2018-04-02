using Orleans;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal class Coordinator : ITracerImpl
    {
        public Coordinator(Logger logger, string id, IGrainFactory grainFactory, ICoordinator partition)
        {
            this.logger = logger;
            this.id = id;
            this.grainFactory = grainFactory;
            this.partition = partition;
        }

        private Logger logger;
        private string id;
        private IGrainFactory grainFactory;
        private static Stopwatch clock;
        private ICoordinator partition;

        private static double ReadClock()
        {
            if (clock == null)
            {
                (clock = new Stopwatch()).Start();
            }
            return clock.Elapsed.TotalMilliseconds;
        }

        public Task<Result<TResult>> CausalComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Causal, op, settings) : Perform(ExecutionMode.Causal, op, settings);
        }

        public Task<Result<TResult>> AtomicComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Atomic, op, settings) : Perform(ExecutionMode.Atomic, op, settings);
        }

        public Task<Result<TResult>> SerializableComposition<TResult>(IComposedOperation<TResult> op, Settings settings)
        {
            return (logger.IsVerbose2 || settings.TraceContext != null)
                ? PerformLogged(ExecutionMode.Serializable, op, settings) : Perform(ExecutionMode.Serializable, op, settings);
        }

        public async Task<Result<TResult>> Perform<TResult>(ExecutionMode mode, IComposedOperation<TResult> op, Settings settings)
        {
            var context = new Context()
            {
                GrainFactory = grainFactory,
                TracerImpl = this,
                IsClient = false,
                CurrentMode = mode,
                Partition = partition,
                PartitionKey = partition == null ? null : id,
                Settings = settings
            };

            var result = await op.Execute(context);

            return new Result<TResult>()
            {
                Value = result,
                StorageOperationsCount = context.StorageOperationsCount,
                ComposedOperationsCount = context.ComposedOperationsCount
            };
        }

        public async Task<Result<TResult>> PerformLogged<TResult>(ExecutionMode mode, IComposedOperation<TResult> op, Settings settings)
        {
            logger.Verbose($"{settings.TraceContext} {id} Composed-{mode} Start {op.GetType().Name}");
            double starttime = ReadClock();

            try
            {

                var context = new Context()
                {
                    GrainFactory = grainFactory,
                    TracerImpl = this,
                    IsClient = false,
                    CurrentMode = mode,
                    Partition = partition,
                    PartitionKey = partition == null ? null : id,
                    Settings = settings
                };

                var result = await op.Execute(context);

                var endtime = ReadClock();
                logger.Verbose($"{settings.TraceContext} {id} Composed-{mode} End {op.GetType().Name} elapsed={endtime - starttime:f2}");

                return new Result<TResult>()
                {
                    Value = result,
                    StorageOperationsCount = context.StorageOperationsCount,
                    ComposedOperationsCount = context.ComposedOperationsCount
                };
            }
            catch (Exception e)
            {
                var endtime = ReadClock();
                logger.Verbose($"{settings.TraceContext} {id} Composed-{mode} End {op.GetType().Name} ! Exception {e.GetType().Name} elapsed={endtime - starttime:f2}");

                throw;
            }
        }

        public void Trace(Context context, string info)
        {
            logger.Info($"{context.Settings.TraceContext} {id} Composed-{context.CurrentMode} {info}");
        }
    }
}
