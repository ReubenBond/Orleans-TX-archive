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
using static GeoBenchmarks.Common.Util;

namespace Comp.Benchmarks
{


    class MiniRobot
    {
        IRobotContext context;
        Stopwatch stopwatch;
        public volatile int reqstarted;
        public volatile int reqfinished;
        public volatile int reqfailed;
        int maxduration;
        int robot;
        int number;
        IClient view;
        IItemGrain[] items;
        ThroughputParameters parameters;
        Random random;
        CancellationToken ctoken;

        public Task Task { get; private set; }


        public MiniRobot(int robot, int number, IClient view, IItemGrain[] items, ThroughputParameters parameters, int maxduration, IRobotContext context, CancellationToken ct)
        {
            this.items = items;
            this.view = view;
            this.parameters = parameters;
            this.robot = robot;
            this.number = number;

            this.random = new Random(number ^ parameters.randomseed);
            this.stopwatch = new Stopwatch();
            this.maxduration = maxduration;
            this.context = context;
            this.ctoken = ct;

            this.Task = Task.Factory.StartNew(() => Start());
        }

        private async Task Start()
        {
            context?.Trace($"minirobot R{robot:D6}.{number}: Start view={view}");

            var stopwatch = new Stopwatch();

            while (!ctoken.IsCancellationRequested)
            {
                stopwatch.Restart();
                TimeSpan time;
                try
                {
                    var r = random.NextDouble() * 100;

                    // update
                    if (r < parameters.updateratio)
                    {
                        var item = items[random.Next(items.Length)];
                        context?.Trace($"minirobot R{robot:D6}.{number}: Update {item}");
                        var task = item.Update(number, reqstarted);
                        Interlocked.Increment(ref reqstarted);
                        await task.WithCancellation(ctoken).ConfigureAwait(false);

                        // read
                    }
                    else
                    {
                        context?.Trace($"minirobot {number}: Read {view}");
                        var task = view.Read();
                        Interlocked.Increment(ref reqstarted);
                        await task.WithCancellation(ctoken).ConfigureAwait(false);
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
                catch (OperationCanceledException e)
                {
                    context?.Trace($"minirobot R{robot:D6}.{number}: Canceled");
                    break;
                }
                catch (Exception e)
                {
                    context?.Trace($"minirobot R{robot:D6}.{number}: Exception {e}");
                    Interlocked.Increment(ref reqfailed);
                    stopwatch.Stop();
                }
            }

        }
    }

}
