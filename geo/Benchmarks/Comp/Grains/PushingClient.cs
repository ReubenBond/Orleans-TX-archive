using Comp.Interfaces;
using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Comp.Benchmarks;
using Orleans.Concurrency;
using Orleans.Runtime;
using Orleans;

namespace Comp.Benchmarks
{
    [Serializable]
    public class PushingClient : BaseClient, IItemListener
    {

        private IItemListener listener;

        protected override async Task Subscribe()
        {
            if (parameters.runClientsInSilo)
                listener = this;
            else
                listener = await Orleans.GrainClient.GrainFactory.CreateObjectReference<IItemListener>(this);

            var tasks = deps.Select((item) => item.Subscribe(listener)).ToList();
            var items = await Task.WhenAll(tasks);
            tags = new Dictionary<int, int>();
            foreach (var item in items)
                tags.Merge(item);
        }

        protected override Task Initialize()
        {
            return Task.CompletedTask; // already done in Subscribe
        }

        // called by a dependency item when it has been mutated
        public void ReceiveResult(Dictionary<int, int> result)
        {
            // handle result unless it is delivered past the shutdown
            if (listener != null)
                HandleResult(result);
        }

        protected override Task UnSubscribe()
        {
            var l = listener;

            listener = null;

            var tasks = deps.Select((item) => item.UnSubscribe(l)).ToList();

            return Task.WhenAll(tasks);
        }

        protected override Task ShutDown()
        {
            return Task.CompletedTask; // already done in UnSubscribe
        }

    }
}
