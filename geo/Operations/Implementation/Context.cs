using Orleans;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Operations.Implementation
{
    internal class Context : IContext
    {
        public IGrainFactory GrainFactory;

        public bool IsClient;

        public ExecutionMode CurrentMode;

        public Settings Settings;

        public IPartition Partition;

        public string PartitionKey;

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

        public Task<TResult> Perform<TState, TResult>(IReadOperation<TState, TResult> operation) where TState:class,new()
        {
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Read(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateOperation<TState> operation) where TState : class, new()
        {
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Update(operation, Settings);
        }

        /// <inheritdoc/>
        public Task<TResult> Perform<TState, TResult>(IUpdateOperation<TState, TResult> operation) where TState : class, new()
        {
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.Update(operation, Settings);
        }

        public Task<TResult> Perform<TState, TResult>(IReadValueOperation<TState, TResult> operation) where TState : struct
        {
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.ReadValue(operation, Settings);
        }

        /// <inheritdoc/>
        public Task Perform<TState>(IUpdateValueOperation<TState> operation) where TState : struct
        {
            var grain = ImplementationSelector.GetPartition(this, operation);
            return grain.UpdateValue(operation, Settings);
        }

        /// <inheritdoc/>
        public Task<TResult> Perform<TState, TResult>(IUpdateValueOperation<TState, TResult> operation) where TState : struct
        {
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

        public Task<TResult> Perform<TResult>(IComposedOperation<TResult> operation)
        {
            var coordinator = ImplementationSelector.GetCoordinator(this, operation);

            var modeToUse = operation.RequiredMode;

            // fall back to the highest mode supported by the selected grain implementation
            if (modeToUse > Settings.MaxSupportedMode)
                modeToUse = Settings.MaxSupportedMode;

            switch(modeToUse)
            {
                case ExecutionMode.Causal:
                    return coordinator.CausalComposition(operation, Settings);
                case ExecutionMode.Atomic:
                    return coordinator.AtomicComposition(operation, Settings);
                case ExecutionMode.Serializable:
                    return coordinator.SerializableComposition(operation, Settings);
                default:
                    throw new NotImplementedException("no such mode: " + operation.RequiredMode);
            }        
        }

        public Task Enqueue(string name, IOperation operation)
        {
            throw new NotImplementedException();
        }
    }
}
