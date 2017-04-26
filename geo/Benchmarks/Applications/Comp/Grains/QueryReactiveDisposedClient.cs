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

    /// <summary>
    /// Creates and then disposes the RC each time it is needed.
    /// </summary>
    [Serializable]
    public class QueryReactiveDisposedClient : BaseClient
    {

        protected IReactiveComputation<Dictionary<int, int>> CreateRc()
        {
            return parameters.runClientsInSilo ? GrainFactory.StartReactiveComputation(Execute) : GrainClient.GrainFactory.StartReactiveComputation(Execute);
        }

        protected override async Task Initialize()
        {
            using (var query = CreateRc())
            {
                // get first result
                var it = query.GetResultTracker();
                tags = await it.NextAsync();
            }
        }

        protected override Task ShutDown()
        {
            return TaskDone.Done;
        }

        // create a new reactive computation object for each mutation
        public override async Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item)
        {
            count++;
            stopwatch.Restart();

            using (var Rc = CreateRc())
            {
                var it = Rc.GetResultTracker();
               
                var result = await it.NextAsync();

                var time1 = stopwatch.Elapsed;

                stopwatch.Stop();

                this.tags = result;

                return new KeyValuePair<TimeSpan, TimeSpan>(time1, time1);
            }
        }
    }
}
#endif
