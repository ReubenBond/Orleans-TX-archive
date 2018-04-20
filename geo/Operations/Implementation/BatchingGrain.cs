using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Orleans;
using Orleans.Concurrency;
using Orleans.EventSourcing;
using Orleans.EventSourcing.CustomStorage;
using Orleans.Runtime;
using Orleans.Serialization;
using Orleans.Storage;


namespace Operations.Implementation
{
    /// <summary>
    /// A non-transactional grain that batches writebacks
    /// </summary>
    [Reentrant]
    class BatchingGrain : Grain, IBatchingGrain 
    {
        private Logger ologger;
        private Logger slogger;
        private Coordinator coordinator;
        private System.Diagnostics.Stopwatch stopwatch;

        private PartitionState state;

        private List<object> writeback = new List<object>();
        private BatchWorker storageWorker;

        private SerializationManager sm;

        public BatchingGrain(SerializationManager sm)
        {
            this.sm = sm;
        }

        public override async Task OnActivateAsync()
        {
            ologger = this.GetLogger("Operations");
            slogger = this.GetLogger("BatchingStorage");
            coordinator = new Coordinator(ologger, this.GetPrimaryKeyString(), GrainFactory, this);
            state = await ReadStateFromStorage();
            storageWorker = new BatchWorkerFromDelegate(this.Work);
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
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(state.Apply(op));
        }

        public Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new()
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            writeback.Add(op);

            state.Apply(op);

            return storageWorker.NotifyAndWaitForWorkToBeServiced();
        }

        public async Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            writeback.Add(op);

            TResult result = state.Apply(op);

            await storageWorker.NotifyAndWaitForWorkToBeServiced();

            return result;
        }

        public Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(state.Apply(op));
        }

        public Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            state.Apply(op);

            return storageWorker.NotifyAndWaitForWorkToBeServiced();
        }

        public async Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            TResult result = state.Apply(op);

            await storageWorker.NotifyAndWaitForWorkToBeServiced();

            return result;
        }

        public async Task Work()
        {
            var batch = writeback;
            writeback = new List<object>();

            await ApplyUpdatesToStorage(batch); // no error handling here... only perf  
        }
 
        public async Task<PartitionState> ReadStateFromStorage()
        {
            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            var result = new PartitionState();

            if (slogger.IsVerbose2)
            {
                stopwatch.Stop();
                slogger.Verbose2($"load elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        public async Task ApplyUpdatesToStorage(IReadOnlyList<object> updates)
        {
            if (slogger.IsVerbose)
            {
                //slogger.Verbose($"start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }


            // to be fair, we have to simulate CPU load somewhat by serializing the written state
            var bytes = sm.SerializeToByteArray(updates);

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            if (slogger.IsVerbose)
            {
                stopwatch.Stop();
                slogger.Verbose($"{this.GetPrimaryKeyString()} batchcommit={updates.Count} elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

        }
    }
}



