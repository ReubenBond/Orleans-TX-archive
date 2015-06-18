using Orleans;
using Orleans.Concurrency;
using Orleans.Transactions;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IControlGrainYCSB : IGrain
    {
        Task SetName(string name);

        Task GetName();
    }
}
