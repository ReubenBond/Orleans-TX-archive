using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Templates
{
    public class RuntimeCounters
    {
        public long ReceivedMessages;
        public long SentMessages;
        public long ActivationCount;
    

        public static async Task<RuntimeCounters> ReadRuntimeCounters(Action<string> trace)
        {
            RuntimeCounters counters = new RuntimeCounters();
            try
            {

                var mgtgrain = GrainClient.GrainFactory.GetGrain<Orleans.Runtime.IManagementGrain>(0);
                var hosts = (await mgtgrain.GetHosts(true)).Keys.ToArray();

                var stats = await mgtgrain.GetRuntimeStatistics(hosts);

                foreach (var s in stats)
                {
                    counters.ReceivedMessages += s.ReceivedMessages;
                    counters.SentMessages += s.SentMessages;
                    counters.ActivationCount += s.ActivationCount;
                }

                trace($"RuntimeCounters: Messages.Received={counters.ReceivedMessages} Messages.Sent={counters.SentMessages} ActivationCount={counters.ActivationCount}");

            }
            catch (Exception e)
            {
                trace($"Error reading runtime counters: {e}");
            }

            return counters;
        }

      

    }
}
