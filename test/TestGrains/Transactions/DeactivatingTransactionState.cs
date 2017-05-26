
using System;
using System.Threading.Tasks;
using Orleans;
using Orleans.Facet;
using Orleans.Runtime;
using Orleans.Serialization;
using Orleans.Transactions;
using UnitTests.GrainInterfaces;

namespace Tester.TransactionsTests
{
    public class DeactivatingTransactionState<TState> : TransactionalState<TState>, IDeactivatingTransactionState<TState>, ITransactionalResource
        where TState : class, new()
    {
        private Grain containerGrain => this.grainActivationContext.GrainInstance;
        private readonly IGrainActivationContext grainActivationContext;
        private readonly IGrainRuntime runtime;
        private Logger trace;

        public TransactionDeactivationPhase DeactivationPhase { get; set; }


        public new TState State => GetState();

        public DeactivatingTransactionState(IGrainActivationContext grainActivationContext, IGrainRuntime runtime, ITransactionAgent transactionAgent, SerializationManager serializationManager)
            : base(grainActivationContext, transactionAgent, serializationManager)
        {
            this.grainActivationContext = grainActivationContext;
            this.runtime = runtime;
        }

        protected override Type FacetType => typeof(IDeactivatingTransactionState<TState>);

        async Task<bool> ITransactionalResource.Prepare(long transactionId, TransactionalResourceVersion? writeVersion, TransactionalResourceVersion? readVersion)
        {
            this.trace.Info($"Grain {this.grainActivationContext.GrainInstance} preparing transaction {transactionId}");
            bool result = await base.Prepare(transactionId, writeVersion, readVersion);
            if (this.DeactivationPhase == TransactionDeactivationPhase.AfterPrepare)
            {
                this.runtime.DeactivateOnIdle(containerGrain);
                this.DeactivationPhase = TransactionDeactivationPhase.None;
                this.trace.Info($"Grain {this.containerGrain} deactivating after transaction {transactionId} prepare");
            }
            return result;
        }

        async Task ITransactionalResource.Commit(long transactionId)
        {
            this.trace.Info($"Grain {this.containerGrain} commiting transaction {transactionId}");
            await base.Commit(transactionId);
            if (this.DeactivationPhase == TransactionDeactivationPhase.AfterCommit)
            {
                this.runtime.DeactivateOnIdle(containerGrain);
                this.DeactivationPhase = TransactionDeactivationPhase.None;
                this.trace.Info($"Grain {this.containerGrain} deactivating after transaction {transactionId} Commit");
            }
        }

        protected override Task BindAsync(IGrainActivationContext context)
        {
            this.trace = this.runtime.GetLogger(this.grainActivationContext.GrainType.Name).GetSubLogger(GetType().Name);
            this.trace.Info($"{GetType().Name} binding to grain {this.containerGrain}.");
            return base.BindAsync(context);
        }

        private TState GetState()
        {
            TState state = base.State;
            if (this.DeactivationPhase == TransactionDeactivationPhase.AfterCall)
            {
                this.runtime.DeactivateOnIdle(containerGrain);
                this.DeactivationPhase = TransactionDeactivationPhase.None;
                var info = TransactionContext.GetTransactionInfo();
                this.trace.Info($"Grain {this.containerGrain} deactivating after transaction {info.TransactionId} call");
            }
            return state;
        }
    }
}
