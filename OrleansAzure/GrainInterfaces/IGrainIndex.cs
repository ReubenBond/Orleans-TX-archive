using Orleans;
using Orleans.Concurrency;
using Orleans.Placement;
using Orleans.Transactions;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IGrainIndex : ITransactionalGrain
    {
        Task AddGrain(IGrainIndexed g);

        Task RemoveGrain(IGrainIndexed g);
    }
}
