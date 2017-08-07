
using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using Orleans.Runtime;
using Orleans.MultiCluster;

#pragma warning disable 1998

namespace Hello.Grains
{  
    [GlobalSingleInstance]
    public class SingleInstanceHelloGrain : Grain, IMultipleHelloGrain
    {
        public Task Hello(string arg)
        {
            GetLogger().Info($"Hello {arg}");

            LastTenMessages.Add(arg);

            if (LastTenMessages.Count > 10)
            {
                LastTenMessages.RemoveAt(0);
            }

            GetLogger().Info($"Notifying {subscribers.Count} subscribers");

            foreach (var o in subscribers)
                o.OnChange();

            GetLogger().Info("Done");

            return Task.CompletedTask;
        }

        List<string> LastTenMessages = new List<string>();

        List<IMultipleHelloGrainObserver> subscribers = new List<IMultipleHelloGrainObserver>();

        public async Task<string[]> GetTopMessagesAsync(bool syncGlobal)
        {
            return LastTenMessages.ToArray();
        }

 
        public async Task Subscribe(IMultipleHelloGrainObserver observer)
        {
            subscribers.Add(observer);
        }
        public async Task Unsubscribe(IMultipleHelloGrainObserver observer)
        {
            subscribers.Remove(observer);
        }
    }
}
