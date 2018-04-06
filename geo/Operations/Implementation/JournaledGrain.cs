using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing;
using Orleans.EventSourcing.CustomStorage;
using Orleans.Runtime;
using Orleans.Serialization;
using Orleans.Storage;
 

namespace Operations.Implementation
{
    [Reentrant]
    class JournaledGrain : JournaledGrain<PartitionState>, IJournaledGrain
    {
        private Logger logger;
        private Coordinator coordinator;

        public override Task OnActivateAsync()
        {
            logger = this.GetLogger("Operations");
            coordinator = new Coordinator(logger, this.GetPrimaryKeyString(), GrainFactory, this);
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



        public Task<TResult> Read<TState, TResult>(IReadOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(TentativeState.Apply(op));
        }

        public async Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            bool success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            return;
        }

        public async Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            bool success = await RaiseConditionalEvent(new PartitionState.ApplicatorWrap<TState, TResult>()
            {
                Operation = op,
                Promise = promise
            });

            if (!success)
                throw new InconsistentStateException();

            return await promise.Task;
        }

        public Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(State.Apply(op));
        }

        public async Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            bool success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            return;
        }

        public async Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            bool success = await RaiseConditionalEvent(new PartitionState.ApplicatorValueWrap<TState, TResult>()
            {
                Operation = op,
                Promise = promise
            });

            if (!success)
                throw new InconsistentStateException();

            return await promise.Task;
        }


      
    }
}



