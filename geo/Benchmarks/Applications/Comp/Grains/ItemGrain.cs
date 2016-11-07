using Comp.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System;
using Orleans;
using Orleans.Runtime;
using Orleans.MultiCluster;
using GeoBenchmarks.Common;
using Comp.Benchmarks;

#pragma warning disable 1998

namespace Comp.Grains
{

    public class ItemGrain : Orleans.Grain, IItemGrain
    {
        Dictionary<int, int> tags = new Dictionary<int, int>();

        // for clients that receive pushes
        List<IItemListener> listeners = new List<IItemListener>();

        int listenercount; // for anonymous refcounting

        //public override Task OnActivateAsync()
        //{
        //    logger = GetLogger();
        //    return TaskDone.Done;
        //}
        //private Logger logger;
        //private void Log(string format, params string[] args)
        //{
        //    logger.Info($"I{this.GetPrimaryKeyLong():D4} {format}", args);
        //}


        public Task<Dictionary<int, int>> Read()
        {
//            Log("Read {0}", Computation.FormatTags(tags));

            return Task.FromResult(tags);
        }

        public Task Update(int client, int count)
        {
//            Log("BeginUpdate {0}", Computation.FormatUpdate(client, count));

            int current;
            if (!tags.TryGetValue(client, out current) || current < count)
            {
                tags[client] = count;
            }

            NotifyListeners();
            //Task.Factory.StartNew(NotifyListeners).Ignore();

//            Log("End Update");
            return TaskDone.Done;
        }

        public Task NotifyListeners()
        {
//            Log("Notify {0}", Computation.FormatTags(tags));
            foreach (var listener in listeners)
            {
                listener.ReceiveResult(tags);
            }
            return TaskDone.Done;
        }

        public Task<Dictionary<int, int>> Subscribe(IItemListener listener)
        {
            listeners.Add(listener);
            return Task.FromResult(tags);
        }

        public Task UnSubscribe(IItemListener listener)
        {
            listeners.Remove(listener);
            if (listeners.Count() == 0)
                DeactivateOnIdle();
            return TaskDone.Done;
        }

        public Task Subscribe()
        {
            listenercount++;
            return TaskDone.Done;
        }

        public Task UnSubscribe()
        {
            listenercount--;
            if (listenercount == 0)
                DeactivateOnIdle();
            return TaskDone.Done;
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return TaskDone.Done;
        }
    }



}
