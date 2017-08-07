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
using System.Threading;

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

        public async Task Update(int client, int count)
        {
//            Log("BeginUpdate {0}", Computation.FormatUpdate(client, count));

            int current;
            if (!tags.TryGetValue(client, out current) || current < count)
            {
                tags[client] = count;
            }

            if (pushsem != null)
            {
                // acquire semaphore so we do not overload threadpool with queued tasks
                await pushsem.WaitAsync(); 
                Task.Factory.StartNew(NotifyListeners).Ignore();
            }
//            Log("End Update");
        }

        private SemaphoreSlim pushsem;

        public void NotifyListeners()
        {
            //            Log("Begin Notify {0}", Computation.FormatTags(tags));
            try
            {
                foreach (var listener in listeners)
                {
                    listener.ReceiveResult(tags);
                }
            }
            finally
            {
                //            Log("End Notify {0}", Computation.FormatTags(tags));

                // release semaphore
                pushsem.Release();
            }
        }

        public Task<Dictionary<int, int>> Subscribe(IItemListener listener)
        {
            listeners.Add(listener);
            if (pushsem == null)
                pushsem = new SemaphoreSlim(1);
            return Task.FromResult(tags);
        }

        public Task UnSubscribe(IItemListener listener)
        {
            listeners.Remove(listener);
            if (listeners.Count() == 0)
                DeactivateOnIdle();
            return Task.CompletedTask;
        }

        public Task Subscribe()
        {
            listenercount++;
            return Task.CompletedTask;
        }

        public Task UnSubscribe()
        {
            listenercount--;
            if (listenercount == 0)
                DeactivateOnIdle();
            return Task.CompletedTask;
        }

        public Task Deactivate()
        {
            DeactivateOnIdle();
            return Task.CompletedTask;
        }
    }



}
