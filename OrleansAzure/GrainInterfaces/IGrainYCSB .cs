using Orleans;
using Orleans.Concurrency;
using Orleans.Placement;
using Orleans.Transactions;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IGrainYCSB : ITransactionalGrain
    {
        Task SetName(string name);

        [ReadOnly]
        Task<string> GetName();
    }
}
