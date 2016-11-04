#if OnReactiveBranch

using Comp.Interfaces;
using Orleans;
using Orleans.Reactive;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{

    [Serializable]
    public class QueryReactiveClient : QueryReactiveDisposedClient 
    {

        IReactiveComputation<Dictionary<int, int>> standingquery;

        protected override async Task  Initialize()
        {
            standingquery = CreateRc();
            // get first result
            using (var it = standingquery.GetResultTracker())
            {
               tags = await it.NextAsync(); 
            }
        }

        protected override Task ShutDown()
        {
            standingquery.Dispose();
            return TaskDone.Done;
        }
    }

}
#endif
