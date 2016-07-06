using Orleans;
using Orleans.Concurrency;
using Orleans.Transactions;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IControlGrainYCSB : IGrainWithIntegerKey
    {
        Task SetName(string name);

        Task GetName();
    }
}
