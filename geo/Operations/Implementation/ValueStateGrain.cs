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
    public class ValueStateGrain<TState> : Grain<TState>, IValueStateGrain<TState> 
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

            return Task.FromResult(op.Execute(State));
        }

        public Task Update(IUpdateValueOperation<TState> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            op.Execute(State, out var newState);

            State = newState;

            return WriteStateAsync();
        }

        public async Task<TResult> Update<TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings)
        {
            if (logger.IsVerbose2 || settings.TraceContext != null)
                logger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var result = op.Execute(State, out var newState);

            State = newState;

            await WriteStateAsync();

            return result;
        }

    }
    
}
     
