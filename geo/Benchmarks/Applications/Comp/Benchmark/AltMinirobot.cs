using Comp.Interfaces;
using GeoBenchmarks.Common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{


    class AltMiniRobot
    {
        IRobotContext context;
        Stopwatch stopwatch;
        public volatile int reqstarted;
        public volatile int reqfinished;
        public volatile int reqfailed;
        bool running;
        int maxduration;
        int number;
        IClient view;
        IItemGrain[] items;
        ThroughputParameters parameters;
        Random random;


        public AltMiniRobot(int number, IClient view, IItemGrain[] items, ThroughputParameters parameters, int maxduration, IRobotContext context)
        {
            this.items = items;
            this.view = view;
            this.parameters = parameters;
            this.number = number;

            this.random = new Random(number ^ parameters.randomseed);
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
                TimeSpan time;
                try
                {
                    var r = random.Next(100);

                    // update
                    if (r < parameters.updateratio)
                    {
                        var item = items[random.Next(items.Length)];
                        var task = item.Update(number, reqstarted).ConfigureAwait(false);
                        Interlocked.Increment(ref reqstarted);
                        await task;

                        // read
                    }
                    else
                    {
                        var task = view.Read().ConfigureAwait(false);
                        Interlocked.Increment(ref reqstarted);
                        await task;
                    }


                    time = stopwatch.Elapsed;
                    stopwatch.Stop();


                    // finished if returned within time bounds bounds
                    if (time.TotalMilliseconds < maxduration)
                    {
                        Interlocked.Increment(ref reqfinished);
                    }

                    // throw away requests that took too long
                    else
                    {
                        Interlocked.Increment(ref reqfailed);
                    }
                }
                catch (Exception e)
                {
                    context.Trace(e.ToString());
                    Interlocked.Increment(ref reqfailed);
                    stopwatch.Stop();
                }
            }
        }

        public void Stop()
        {
            this.running = false;
        }

    }

}
