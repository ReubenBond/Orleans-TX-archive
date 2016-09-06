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
        public override Task<Dictionary<int, int>> Initialize()
        {
            var resultTask = Execute();
            var bg = PeriodicTask(TimeSpan.FromMilliseconds(this.lparameters.pollinterval)); // don't await - it runs in background
            return resultTask;
        }


        public async Task PeriodicTask(TimeSpan pollperiod)
        {
            try
            {
                while (!ctokensource.Token.IsCancellationRequested)
                {
                    await Task.Delay(pollperiod, ctokensource.Token); ;

                    var result = await Execute(); ;
                    HandleResult(result);
                }

                //completed.SetResult(null);
            }
            catch (TaskCanceledException)
            {
                // counts as normal termination
                //completed.SetResult(null);
            }
            catch (Exception e)
            {
                completed.SetException(e);
            }
        }

    }
}
