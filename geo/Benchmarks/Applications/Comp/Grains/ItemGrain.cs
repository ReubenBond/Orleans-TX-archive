using Comp.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System;
using Orleans;
using Orleans.MultiCluster;
using GeoBenchmarks.Common;

#pragma warning disable 1998

namespace Comp.Grains
{

    public class ItemGrain : Orleans.Grain, IItemGrain
    {
        Dictionary<int, int> tags = new Dictionary<int, int>();
        List<IItemListener> listeners = new List<IItemListener>();

        public Task<Dictionary<int, int>> Read()
        {
            return Task.FromResult(tags);
        }

        public Task Update(int client, int count)
        {
            int current;
            if (!tags.TryGetValue(client, out current) || current < count)
            {
                tags[client] = count;
            }
            Task.Factory.StartNew(NotifyListeners);
            return TaskDone.Done;
        }

        public async Task NotifyListeners()
        {
            foreach (var listener in listeners)
            {
                listener.ReceiveResult(tags);
            }
        }

        public Task<Dictionary<int,int>> Subscribe(IItemListener listener)
        {
            listeners.Add(listener);
            return Task.FromResult(tags);
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return TaskDone.Done;
        }
    }



}
