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
    public class StateGrainBucket<TState> : Grain<Dictionary<string, TState>>, IStateGrainBucket<TState>
        where TState : class, new()
    {


        private Logger logger;
        public override Task OnActivateAsync()
        {
            logger = this.GetLogger("Operations");
            return base.OnActivateAsync();
        }

        public Task<TResult> Read<TResult>(IReadOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");


            TState state;
            if (!State.TryGetValue(op.Key, out state))
            {
                State.Add(op.Key, state = new TState());
            }

            var result = op.Execute(state);

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            TState state;
            if (!State.TryGetValue(op.Key, out state))
            {
                State.Add(op.Key, state = new TState());
            }

            op.Execute(state);

            return WriteStateAsync();
        }

        public async Task<TResult> Update<TResult>(IUpdateOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            TState state;
            if (!State.TryGetValue(op.Key, out state))
            {
                State.Add(op.Key, state = new TState());
            }

            var result = op.Execute(state);

            await WriteStateAsync();

            return result;
        }

    }
}
