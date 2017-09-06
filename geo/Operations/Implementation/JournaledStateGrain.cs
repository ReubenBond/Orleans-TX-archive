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
using Orleans.Concurrency;
using Orleans.Storage;

namespace GeoBenchmarks.Operations.Implementation
{

    [Reentrant]
    public class JournaledStateGrain<TState> : JournaledGrain<TState, IUpdateOperation<TState>>, IJournaledStateGrain<TState>
        where TState : class, new()
    {
        private Logger logger;


        //constructor method
        public JournaledStateGrain(
            SerializationManager sm
            )
        {
            logger = this.GetLogger("Operations");
            this.sm = sm;
        }

        protected override void TransitionState(TState state, IUpdateOperation<TState> op)
        {
            op.Execute(state);
        }

        public Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");
            return Task.FromResult(op.Execute(TentativeState));
        }

        private SerializationManager sm;

        public async Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            await ConfirmEvents();
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Mixed {op.TargetName(settings)} {op.GetType().Name}");

            // TODO improve api to avoid this extra copy

            var state = (TState)sm.DeepCopy(TentativeState);

            var result = op.Execute(state);

            var success = await RaiseConditionalEvent(new MixedOperationWrapper<TState,TReturn>() { Operation = op });

            if (!success)
                throw new InconsistentStateException();

            return result;
        }
 
    

    }
}
