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
    [StorageProvider(ProviderName="Default")]
    public class StateGrain<TState> : Grain<TState>, IStateGrain<TState>
        where TState : class, new()
    {


        private Logger logger;
        public override Task OnActivateAsync()
        {
            logger = this.GetLogger("Operations");
            return base.OnActivateAsync();
        }

        public Task<TReturn> Read<TReturn>(IReadOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Read {op.TargetName(settings)} {op.GetType().Name}");

            var result = op.Execute(State);

            return Task.FromResult(result);
        }

        public Task Update(IUpdateOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            op.Execute(State);

            return WriteStateAsync();      
        }

        public async Task<TReturn> Mixed<TReturn>(IMixedOperation<TState, TReturn> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Mixed {op.TargetName(settings)} {op.GetType().Name}");

            var result = op.Execute(State);

            await WriteStateAsync();

            return result;
        }

    }
}
