using UnitTests.GrainInterfaces;

namespace Orleans.Transactions.Tests
{
    public interface IDeactivatingTransactionState<out TState> : ITransactionalState<TState> where TState : class, new()
    {
        TransactionDeactivationPhase DeactivationPhase { get; set; }
    }
}