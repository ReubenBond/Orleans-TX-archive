using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Orleans.MultiCluster;
using Orleans.Runtime;

#pragma warning disable 1998

namespace Hello.Grains
{
    /// <summary>
    /// Grain implementation class Grain1.
    /// </summary>
    [OneInstancePerCluster]
    public class HelloGrain : Grain, IHelloGrain
    {
        public async Task<string> Hello(string arg)
        {

            var config = Config.GetConfiguration();

            GetLogger().Info($"Hello {arg} ConductorEndpoint={config.GetConductorEndpoint()} ConductorStorage={config.GetConductorStorage()}");

            // echo
            return "Hello From Orleans #" + arg;
        }
    }

   
}
