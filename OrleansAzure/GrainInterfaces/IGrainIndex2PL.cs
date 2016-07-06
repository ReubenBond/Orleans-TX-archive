using Orleans;
using Orleans.Concurrency;
using Orleans.Placement;
using Orleans.Transactions;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IGrainIndex2PL : IGrainWithIntegerKey
    {
        Task AddGrain(IGrainIndexed2PL g);

        Task RemoveGrain(IGrainIndexed2PL g);

        Task Save();
    }
}
