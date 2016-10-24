#if OnReactiveBranch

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
    [Serializable]
    public class ReactiveClient : BaseClient
    {

        private IReactiveComputation<Dictionary<int, int>> Rc;

        public override Task<Dictionary<int, int>> Initialize()
        {
            return Subscribe();
        }

        public async override Task ShutDown(bool isgrain)
        {
            if (Rc != null)
            {
                Rc.Dispose();
            }
            await base.ShutDown(isgrain);
        }


        public async Task<Dictionary<int, int>> Subscribe()
        {
            Rc = this.parameters.runClientsInSilo ? GrainFactory.StartReactiveComputation(Execute) : GrainClient.GrainFactory.StartReactiveComputation(Execute);
            var it = Rc.GetResultTracker();
            var result = await it.NextAsync();
            var task = ListenForResults(it);
            return result;
        }

        private async Task ListenForResults(IResultTracker<Dictionary<int, int>> it)
        {
            try { 
                while (!ctokensource.IsCancellationRequested)
                {
                    var result = await it.NextAsync().WithCancellation(ctokensource.Token);
                    this.tags = result;
                    HandleResult(result);
                }
                //completed.SetResult(null);
            } catch (ComputationDisposedException)
            {
                // counts as normal termination
                //completed.SetResult(null);
            } catch (OperationCanceledException)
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

#endif
