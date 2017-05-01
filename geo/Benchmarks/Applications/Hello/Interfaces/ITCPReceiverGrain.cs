using Orleans;
using System;
using System.Net;
using System.Threading.Tasks;

namespace Hello.Interfaces
{
    /// <summary>
    /// Grain interface IGrain1
    /// </summary>
    public interface ITCPReceiverGrain : IGrainWithIntegerKey
    {
          Task<string> Init(int port);

          Task<string> Listen();
    }

   
}
