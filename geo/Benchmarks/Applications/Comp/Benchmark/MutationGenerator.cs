using Comp.Interfaces;
using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{

    
    class MutationGenerator
    {
        IRobotContext context;
        Stopwatch stopwatch;
        IItemGrain item;
        public volatile int reqfinished;
        public volatile int reqstarted;
        public volatile int reqfailed;
        bool running;
        int number;
        int maxduration;


        public MutationGenerator(IItemGrain item, int number, int maxduration, IRobotContext context)
        {
            this.item = item;
            this.number = number;

            this.stopwatch = new Stopwatch();
            this.running = true;
            this.maxduration = maxduration;
            this.context = context;
        }

        public async Task Start()
        {
                var stopwatch = new Stopwatch();

                while (running)
                {
                    stopwatch.Restart();
                    try
                    {
                        var task = item.Update(number, reqstarted).ConfigureAwait(false);
                        Interlocked.Increment(ref reqstarted);
                        await task;
                        var time = stopwatch.Elapsed;
                        stopwatch.Stop();

                        // throw away requests that took longer than the size of the sliding window
                        if (time.TotalMilliseconds < maxduration)
                    {
                        Interlocked.Increment(ref reqfinished);
                    }
                    else
                    {
                        Interlocked.Increment(ref reqfailed);
                    }
                }
                catch (Exception e)
                {
                    context.Trace(e.ToString());
                    Interlocked.Increment(ref reqfailed);
                }
            }
        }

        public void Stop()
        {
            this.running = false;
        }

    }

}
