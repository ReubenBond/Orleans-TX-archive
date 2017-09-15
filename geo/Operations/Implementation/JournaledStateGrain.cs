using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Orleans;
using Orleans.EventSourcing.Transactions;
using Orleans.Runtime;
using Orleans.Serialization;
using Orleans.EventSourcing;
using Orleans.EventSourcing.CustomStorage;
using Orleans.Concurrency;
using Orleans.Storage;

namespace GeoBenchmarks.Operations.Implementation
{

    [Reentrant]
    public class JournaledStateGrain<TState> : JournaledGrain<TState, IStorageOperation<TState>>, IJournaledStateGrain<TState> 
        where TState : class, new()
    {
        private Logger logger;
        private SerializationManager sm;

        //constructor method
        public JournaledStateGrain(
                SerializationManager sm,
                Factory<string, Logger> loggerFactory
             )
        {
            logger = loggerFactory("Operations");
            this.sm = sm;
        }

        protected override void TransitionState(TState state, IStorageOperation<TState> op)
        {
            dynamic o = op;
            o.Execute(state);
        }

        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");
            return Task.FromResult(op.Execute(TentativeState));
        }

        public async Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            await ConfirmEvents();
        }

        public async Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            // need spurious copy because ES api is too limited

            var state = (TState)sm.DeepCopy(TentativeState);

            var result = op.Execute(state);

            var success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            return result;
        }
    }
}
