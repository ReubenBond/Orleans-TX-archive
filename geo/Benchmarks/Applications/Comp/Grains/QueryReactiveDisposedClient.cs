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
#if OnReactiveBranch

    [Serializable]
    public class QueryReactiveDisposedClient : BaseClient
    {
        IReactiveComputation<Dictionary<int, int>> standingquery;

     
        public override async Task Initialize()
        {
            standingquery = this.lparameters.runClientsInSilo ? GrainFactory.StartReactiveComputation(Execute) : GrainClient.GrainFactory.StartReactiveComputation(Execute);
            using (var it = standingquery.GetResultTracker())
            {
                tags = await it.NextAsync(); // get first result
            }
        }

        public override Task ShutDown(bool isgrain)
        {
            standingquery.Dispose();
            return base.ShutDown(isgrain);
        }

        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            stopwatch.Restart();

            using (var Rc = this.lparameters.runClientsInSilo ? GrainFactory.StartReactiveComputation(Execute) : GrainClient.GrainFactory.StartReactiveComputation(Execute))
            {
                var it = Rc.GetResultTracker();
                using (var task = it.NextAsync())
                {
                    var result = await task;
                    var time1 = stopwatch.Elapsed;
                    stopwatch.Stop();

                    this.tags = result;

                    return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
                }
            }
        }
    }

#endif
}
