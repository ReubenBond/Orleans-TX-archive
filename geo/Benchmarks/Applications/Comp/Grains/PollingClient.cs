using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    [Serializable]
    public class PollingClient : BaseClient
    {
        Random random;

        protected override async Task Initialize()
        {
            ctokensource = new CancellationTokenSource();
            random = new Random(this.parameters.randomseed ^ this.viewnumber);

            tags = await Execute();

            periodictask = PeriodicTask(); // don't await - it runs in background

        //    timer = this.RegisterTimer(async (_) =>
        //    {
        //        if (timer == null)
        //            return;
        //        try
        //        {
        //            var result = await Execute();
        //            HandleResult(result);
        //        }
        //        catch (Exception e)
        //        {
        //            Fail("exception in PeriodicTask: " + e);
        //        }

        //    },
        //    null,
        //    TimeSpan.FromMilliseconds(this.parameters.pollinterval * (1 + random.NextDouble())),
        //    TimeSpan.FromMilliseconds(this.parameters.pollinterval * (0.9 + (random.NextDouble() * 0.2))));
        }

        protected CancellationTokenSource ctokensource;
        //private IDisposable timer;
        private Task periodictask;

        public async Task PeriodicTask()
        {
            // ensure periods are staggered by adding random startup delay
            await Task.Delay((int)(this.parameters.pollinterval * (0.5 + random.NextDouble())));

            var randomizationfactor = 0.9 + (random.NextDouble() * 0.2); // plus/minus 10%
            var pollinterval = this.parameters.pollinterval * randomizationfactor;

            while (!ctokensource.Token.IsCancellationRequested)
            {
                try
                {
                    var stopwatch = new Stopwatch();
                    stopwatch.Start();
                    var result = await Execute();
                    HandleResult(result);
                    stopwatch.Stop();

                    if (pollinterval > stopwatch.ElapsedMilliseconds)

                    await Task.Delay(TimeSpan.FromMilliseconds(pollinterval - stopwatch.ElapsedMilliseconds), ctokensource.Token);
                }
                catch (TaskCanceledException)
                {
                    // counts as normal termination
                }
                catch (Exception e)
                {
                    Fail("exception in PeriodicTask: " + e);
                }
            }
        }

        protected override async Task ShutDown()
        {
            ctokensource.Cancel();
            //timer.Dispose();
            //timer = null;
            await periodictask;
        }

    }
}
