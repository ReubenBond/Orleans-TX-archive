using Orleans;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal class Context : IContext, ITracer
    {
        public IGrainFactory GrainFactory;

        public ITracerImpl TracerImpl;

        public bool IsClient;

        public ExecutionMode CurrentMode;

        public Settings Settings;

        public ICoordinator Partition;

        public string PartitionKey;

        internal int StorageOperationsCount;

        internal int ComposedOperationsCount;

        public string TraceContext
        {
            get
            {
                return Settings.TraceContext;
            }
            set
            {
                Settings.TraceContext = value;
            }
        }

        public IPartitionOracle PartitionOracle
        {
            get
            {
                return Settings.PartitionOracle;
            }
            set
            {
                Settings.PartitionOracle = value;
            }
        }

        ITracer IContext.Tracer => TracerImpl == null ? null : this;

        public void Trace(string info)
        {
            TracerImpl.Trace(this, info);
        }


        public Task<TResult> Perform<TState, TResult>(IReadOperation<TState, TResult> operation) where TState:class,new()
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Read(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateOperation<TState> operation) where TState : class, new()
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Update(operation, Settings);
        }

        /// <inheritdoc/>
        public Task<TResult> Perform<TState, TResult>(IUpdateOperation<TState, TResult> operation) where TState : class, new()
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Update(operation, Settings);
        }

        public Task<TResult> Perform<TState, TResult>(IReadValueOperation<TState, TResult> operation) where TState : struct
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.ReadValue(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateValueOperation<TState> operation) where TState : struct
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.UpdateValue(operation, Settings);
        }

        /// <inheritdoc/>
        public Task<TResult> Perform<TState, TResult>(IUpdateValueOperation<TState, TResult> operation) where TState : struct
        {
            StorageOperationsCount++;
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.UpdateValue(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform(NoOperation operation)  
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task<TResult> Perform<TResult>(ConstantOperation<TResult> operation)
        {
            return Task.FromResult(operation.Result);
        }

        public async Task<TResult> Perform<TResult>(IComposedOperation<TResult> operation)
        {
            ComposedOperationsCount++;

            var coordinator = ImplementationSelector.GetCoordinator(this, operation, out var modeToUse);
            Result<TResult> result; 
            switch(modeToUse)
            {
                case ExecutionMode.Causal:
                    result = await coordinator.CausalComposition(operation, Settings);
                    break;
                case ExecutionMode.Atomic:
                    result = await coordinator.AtomicComposition(operation, Settings);
                    break;
                case ExecutionMode.Serializable:
                    result = await coordinator.SerializableComposition(operation, Settings);
                    break;
                default:
                    throw new NotImplementedException("no such mode: " + operation.RequiredMode);
            }

            StorageOperationsCount += result.StorageOperationsCount;
            ComposedOperationsCount += result.ComposedOperationsCount;

            return result.Value;
        }

        public Task Enqueue(string name, IOperation operation)
        {
            throw new NotImplementedException();
        }

        public void ResetCounters()
        {
            ComposedOperationsCount = 0;
            StorageOperationsCount = 0;
        }

        public void GetCounters(out int storageOperationsCount, out int composedOperationsCount)
        {
            storageOperationsCount = StorageOperationsCount;
            composedOperationsCount = ComposedOperationsCount;
        }
    }
}
