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
        IDisposable periodictimer;
        Random random;
        int offset;

        public override Task<Dictionary<int, int>> Initialize()
        {
            random = new Random();
            offset = parameters.pollinterval / 2;
            var resultTask = Execute();
            var task = PeriodicTask(this.parameters.pollinterval); // don't await - it runs in background
            return resultTask;
        }


        public void TimerTask(int pollperiod)
        {
            try
            {
                periodictimer = RegisterTimer(async _ =>
               {
                   var result = await Execute();
                   HandleResult(result);
                   this.tags = result;
               }, null, TimeSpan.FromSeconds(0), TimeSpan.FromMilliseconds(pollperiod - offset + random.Next(2 * offset)));

            }
            catch (TaskCanceledException)
            {
                // counts as normal termination
                //completed.SetResult(null);
            }
            catch (Exception e)
            {
                //completed.SetException(e);
            }
        }


        public async Task PeriodicTask(int pollperiod)
        {
          
            while (!ctokensource.Token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(pollperiod - offset + random.Next(2 * offset), ctokensource.Token);

                    var result = await Execute();
                    HandleResult(result);
                    this.tags = result;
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

        public override Task ShutDown(bool isgrain)
        {
            if (periodictimer != null)
            {
                periodictimer.Dispose();
            }
            return base.ShutDown(isgrain);
        }

    }
}
