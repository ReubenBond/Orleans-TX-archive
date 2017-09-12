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
using Orleans.Providers;

namespace GeoBenchmarks.Operations.Implementation
{
    [StorageProvider(ProviderName = "Default")]
    public class ValueStateGrainBucket<TState> : Grain<Dictionary<string, TState>>, IValueStateGrainBucket<TState>
        where TState : struct
    {


        private Logger logger;
        public override Task OnActivateAsync()
        {
            logger = this.GetLogger("Operations");
            return base.OnActivateAsync();
        }

        public Task<TResult> Read<TResult>(IReadValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");


            TState state;
            if (!State.TryGetValue(op.Key, out state))
            {
                State.Add(op.Key, state);
            }

            return Task.FromResult(op.Execute(state));
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            TState state;
            TState newState;

            State.TryGetValue(op.Key, out state);
           
            op.Execute(state, out newState);

            State[op.Key] = newState;

            return WriteStateAsync();
        }

        public async Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            TState state;
            TState newState;

            State.TryGetValue(op.Key, out state);

            TResult result = op.Execute(state, out newState);

            State[op.Key] = newState;

            await WriteStateAsync();

            return result;
        }

    }
}
