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

namespace Comp.Benchmarks
{
    [Serializable]
    public class PushingClient : BaseClient, IItemListener
    {
   
        public override Task<Dictionary<int,int>> Initialize()
        {
            return Subscribe();
        }

        public async Task<Dictionary<int, int>> Subscribe()
        {
            try
            {
                var o = this.parameters.runClientsInSilo ? this : await Orleans.GrainClient.GrainFactory.CreateObjectReference<IItemListener>(this);
                var tasks = deps.Select((item) => item.Subscribe(o));
                var items = await Task.WhenAll(tasks);
                var results = new Dictionary<int, int>();
                foreach (var item in items)
                    results.Merge(item);
                return results;
            } catch (Exception e)
            {
                throw e;
            }
        }

        // called by a dependency item when it has been mutated
        public void ReceiveResult(Dictionary<int, int> result)
        {
            Computation.Merge(this.tags, result);
            HandleResult(result);
        }
    }
}
