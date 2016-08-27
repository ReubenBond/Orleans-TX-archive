using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using Orleans.Reactive;
using Orleans.Runtime.Reactive;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public class ReactiveClient : BaseClient
    {

        private IReactiveComputation<Dictionary<int, int>> Rc;

        public override Task<Dictionary<int, int>> Initialize()
        {
            return Subscribe();
        }

        public async override Task ShutDown()
        {
            await base.ShutDown();
            Rc.Dispose();
        }


        public async Task<Dictionary<int, int>> Subscribe()
        {

            Rc = GrainClient.GrainFactory.StartReactiveComputation(computation);
            var it = Rc.GetResultEnumerator();
            var result = await it.NextResultAsync();
            var task = ListenForResults(it);
            return result;
        }

        private async Task ListenForResults(IResultEnumerator<Dictionary<int, int>> it)
        {
            try { 
                while (!ctokensource.IsCancellationRequested)
                {
                    var result = await it.NextResultAsync().WithCancellation(ctokensource.Token);
                    HandleResult(result);
                }
                //completed.SetResult(null);
            } catch (ComputationStopped)
            {
                // counts as normal termination
                //completed.SetResult(null);
            } catch (TaskCanceledException)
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
