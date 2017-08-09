using System.Threading.Tasks;
using UnitTests.GrainInterfaces;
using UnitTests.Grains;

namespace Orleans.Transactions.Tests
{
    public class SingleStateDeactivatingTransactionalGrain : Grain, IDeactivatingTransactionTestGrain
    {
        private readonly IDeactivatingTransactionState<GrainData> data;

        public SingleStateDeactivatingTransactionalGrain(
            [TransactionalState(TransactionTestConstants.TransactionStore)]
            IDeactivatingTransactionState<GrainData> data)
        {
            this.data = data;
        }

        public Task Set(int newValue)
        {
            this.data.State.Value = newValue;
            this.data.Save();
            return Task.CompletedTask;
        }

        public Task Add(int numberToAdd, TransactionDeactivationPhase deactivationPhase = TransactionDeactivationPhase.None)
        {
            this.data.DeactivationPhase = deactivationPhase;
            this.data.State.Value += numberToAdd;
            this.data.Save();
            return Task.CompletedTask;
        }

        public Task<int> Get()
        {
            return Task.FromResult<int>(this.data.State.Value);
        }

        public Task Deactivate()
        {
            this.DeactivateOnIdle();
            return Task.CompletedTask;
        }
    }
}