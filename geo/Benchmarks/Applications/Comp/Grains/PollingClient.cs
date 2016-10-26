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
        int offset;

        public override async Task Initialize()
        {
            completed = new TaskCompletionSource<Exception>();
            ctokensource = new CancellationTokenSource();
            random = new Random();
            offset = parameters.pollinterval / 2;
            tags = await Execute();
            PeriodicTask(this.parameters.pollinterval).Ignore(); // don't await - it runs in background
        }

        protected CancellationTokenSource ctokensource;
        protected TaskCompletionSource<Exception> completed;


        public async Task PeriodicTask(int pollperiod)
        {
            try
            {
                while (!ctokensource.Token.IsCancellationRequested)
                {
                    await Task.Delay(pollperiod - offset + random.Next(2 * offset), ctokensource.Token);

                    var result = await Execute();
                    HandleResult(result);

                }
                completed.SetResult(null);
            }
            catch (TaskCanceledException)
            {
                // counts as normal termination
                completed.SetResult(null);
            }
            catch (Exception e)
            {
                completed.SetResult(e);
                Fail("exception in PeriodicTask: " + e);
            }
        }

        public override async Task ShutDown(bool isgrain)
        {
            ctokensource.Cancel();

            await completed.Task;

            await base.ShutDown(isgrain);
        }

    }
}
