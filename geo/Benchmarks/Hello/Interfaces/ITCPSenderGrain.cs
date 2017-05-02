using Orleans;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;

namespace Hello.Interfaces
{
    /// <summary>
    /// Grain interface IGrain1
    /// </summary>
    public interface ITCPSenderGrain : IGrainWithIntegerKey
    {
        Task<string> SayHello(string address, int port, int reps);
    }
}
