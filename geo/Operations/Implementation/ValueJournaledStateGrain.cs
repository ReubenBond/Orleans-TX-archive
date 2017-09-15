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
    public class ValueJournaledStateGrain<TState> : JournaledGrain<Box<TState>, IStorageOperation<TState>>, IValueJournaledStateGrain<TState>
        where TState : struct
    {

        private readonly Logger logger;
        private readonly SerializationManager sm;
        private readonly ICustomTransactionalStorage<Box<TState>, IStorageOperation<TState>> customStorage;

        //constructor method
        public ValueJournaledStateGrain(
                SerializationManager sm,
                Factory<string, Logger> loggerFactory)
        {
            logger = loggerFactory("Operations");
            this.sm = sm;
        }

        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(op.Execute(TentativeState.State));
        }


        public async Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            await ConfirmEvents();
        }

        public async Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            // need spurious copy because ES api is too limited

            var state = (TState) sm.DeepCopy(TentativeState.State);

            var result = op.Execute(state, out var newState);

            var success = await RaiseConditionalEvent(op);

            if (!success)
                throw new InconsistentStateException();

            return result;
        }



    }
}
