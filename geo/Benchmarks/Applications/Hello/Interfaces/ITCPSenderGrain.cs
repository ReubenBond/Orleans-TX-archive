using Orleans;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Hello.Interfaces
{
    /// <summary>
    /// Grain interface IGrain1
    /// </summary>
    public interface ITCPSenderGrain : IGrainWithIntegerKey
    {
        Task<string> SayHello(int reps);
    }
}
