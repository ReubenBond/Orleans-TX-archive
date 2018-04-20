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
    [Reentrant]
    class JournaledGrain : JournaledGrain<PartitionState>, IJournaledGrain, ICustomStorageInterface<PartitionState,object>
    {
        private Logger ologger;
        private Logger slogger;
        private Coordinator coordinator;
        private int version;
        private System.Diagnostics.Stopwatch stopwatch;
        private SerializationManager sm;

        public JournaledGrain(SerializationManager sm)
        {
            this.sm = sm;
        }

        public override Task OnActivateAsync()
        {
            ologger = this.GetLogger("Operations");
            slogger = this.GetLogger("BatchingStorage");
            coordinator = new Coordinator(ologger, this.GetPrimaryKeyString(), GrainFactory, this);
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
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(TentativeState.Apply(op));
        }

        public Task Update<TState>(IUpdateOperation<TState> op, Settings settings) where TState : class, new()
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            RaiseEvent(op);

            return ConfirmEvents();
        }

        public async Task<TResult> Update<TState, TResult>(IUpdateOperation<TState, TResult> op, Settings settings) where TState : class, new()
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            RaiseEvent(new PartitionState.ApplicatorWrap<TState, TResult>()
            {
                Operation = op,
                Promise = promise
            });

            await ConfirmEvents();

            return await promise.Task;
        }

        public Task<TResult> ReadValue<TState, TResult>(IReadValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Read   {op.TargetName(settings)} {op.GetType().Name}");

            return Task.FromResult(State.Apply(op));
        }

        public Task UpdateValue<TState>(IUpdateValueOperation<TState> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            RaiseEvent(op);

            return ConfirmEvents();
        }

        public async Task<TResult> UpdateValue<TState, TResult>(IUpdateValueOperation<TState, TResult> op, Settings settings) where TState : struct
        {
            if (ologger.IsVerbose2 || settings.TraceContext != null)
                ologger.Verbose($"{settings.TraceContext} Update {op.TargetName(settings)} {op.GetType().Name}");

            var promise = new TaskCompletionSource<TResult>();

            RaiseEvent(new PartitionState.ApplicatorValueWrap<TState, TResult>()
            {
                Operation = op,
                Promise = promise
            });

            await ConfirmEvents();

            return await promise.Task;
        }

        public async Task<KeyValuePair<int, PartitionState>> ReadStateFromStorage()
        {
            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            var result = new KeyValuePair<int, PartitionState>(0, new PartitionState());
            version = 0;

            if (slogger.IsVerbose2)
            {
                stopwatch.Stop();
                slogger.Verbose2($"load elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return result;
        }

        public async Task<bool> ApplyUpdatesToStorage(IReadOnlyList<object> updates, int expectedversion)
        {

            if (slogger.IsVerbose)
            {
                //slogger.Verbose($"start store, simulated delay={RuntimeConfiguration.Instance.SimulatedStorageDelay}");
                if (stopwatch == null)
                    stopwatch = new System.Diagnostics.Stopwatch();
                stopwatch.Restart();
            }

            if (expectedversion != version)
                return false;

            // to be fair, we have to simulate CPU load somewhat by serializing the written state
            var bytes = sm.SerializeToByteArray(updates);

            if (!RuntimeConfiguration.Instance.InitMode)
                await Task.Delay(RuntimeConfiguration.Instance.SimulatedStorageDelay).ConfigureAwait(false);

            version += updates.Count;

            if (slogger.IsVerbose)
            {
                stopwatch.Stop();
                slogger.Verbose($"{this.GetPrimaryKeyString()} batchcommit={updates.Count} elapsed={stopwatch.ElapsedMilliseconds:f2}");
            }

            return true;
        }

    }
}



