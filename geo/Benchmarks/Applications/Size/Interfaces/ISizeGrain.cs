using Orleans;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Size.Interfaces
{
    // The grain supports two operations, to read an array of bytes, or to write an array of bytes
    public interface ISizeGrain : Orleans.IGrainWithIntegerKey
    {
        
        Task<ReadResponse> Read(int length, int deactivate_threshold=int.MaxValue);


        Task<bool> Write(Byte[] payload, int deactivate_threshold = int.MaxValue, bool startstats = false);


        Task<bool> Edit(Byte[] payload, int size, int offset, int deactivate_threshold = int.MaxValue);
        

        Task<StatResult> Collect();
        
    }

    [Serializable]
    public class ReadResponse
    {
        public Byte[] Content { get; set; }
        public bool CacheHit { get; set; }
    }

    [Serializable]
    public class StatResult
    {
        public Dictionary<String, long> eventCounters { get; set; }

        public List<float> stabilizationLatenciesInMsecs { get; set; }

        public void Merge(StatResult other)
        {
            foreach (var kvp in other.eventCounters)
                eventCounters[kvp.Key] += kvp.Value;
            stabilizationLatenciesInMsecs.AddRange(other.stabilizationLatenciesInMsecs);
        }

    }
}
