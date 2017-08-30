using Orleans;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Runtime
{
    public interface IOrleansLogLevels
    {
        IEnumerable<KeyValuePair<string, Severity>> OrleansLogLevels { get; }
    }

    public static class LogLevels
    {

        public static async Task SetLogLevels(IOrleansLogLevels orleansLogLevels, Action<string> trace)
        {
            try
            {
                var loglevels = orleansLogLevels.OrleansLogLevels.ToList();
                var mgtgrain = GrainClient.GrainFactory.GetGrain<Orleans.Runtime.IManagementGrain>(0);
                var hosts = (await mgtgrain.GetHosts(true)).Keys.ToArray();
                foreach (var kvp in loglevels)
                    foreach (var host in hosts)
                        try
                        {
                            await mgtgrain.SetLogLevel(new Orleans.Runtime.SiloAddress[1] { host }, kvp.Key, (int)kvp.Value);
                            trace($"{host} logger {kvp.Key}={kvp.Value}");
                        }
                        catch (ArgumentException)
                        {
                            trace($"{host} logger {kvp.Key} not found");
                        }
            }
            catch (Exception e)
            {
                trace($"Error setting log level: {e}");
            }
        }

    }
}
