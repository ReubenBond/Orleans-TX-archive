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

            // ensure periods are staggered by adding random startup delay
            await Task.Delay((int)(this.parameters.pollinterval * random.NextDouble()));

            tags = await Execute();
            periodictask = PeriodicTask(); // don't await - it runs in background
        }

        protected CancellationTokenSource ctokensource;
        private Task periodictask;

        public async Task PeriodicTask()
        {
            while (!ctokensource.Token.IsCancellationRequested)
            {
                try
                {
                    var result = await Execute();
                    HandleResult(result);

                    var randomizationfactor = 0.8 * (random.NextDouble() * 0.4); // plus/minus 20%
                    await Task.Delay((int)(this.parameters.pollinterval * randomizationfactor), ctokensource.Token);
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
            await periodictask;
        }

    }
}
