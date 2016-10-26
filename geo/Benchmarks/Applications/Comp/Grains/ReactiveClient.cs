#if OnReactiveBranch

using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using Orleans.Runtime;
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

        public override async Task Initialize()
        {
            completed = new TaskCompletionSource<Exception>();
            ctokensource = new CancellationTokenSource();

            Rc = this.parameters.runClientsInSilo ? GrainFactory.StartReactiveComputation(Execute) : GrainClient.GrainFactory.StartReactiveComputation(Execute);

            var it = Rc.GetResultTracker();
           
            tags = await it.NextAsync().WithTimeout(TimeSpan.FromSeconds(25), "firstresult");      

            ListenForResults(it).Ignore(); // don't await - runs in background
        }

        public async override Task ShutDown(bool isgrain)
        {
            try
            {
                Log("Disposing Computation");

                if (Rc != null)
                {
                    Rc.Dispose();
                }

                Log("Canceling Waiters");

                ctokensource.Cancel();

                Log("Awaiting Completion");

                await completed.Task;

                Log("Awaiting base.ShutDown");
                
                await base.ShutDown(isgrain);

                Log("Shut Down Complete");
            }
            catch (Exception e)
            {
                Fail($"exception caught while shutting down the client: {e}");
            }
        }

        protected CancellationTokenSource ctokensource;
        protected TaskCompletionSource<Exception> completed;


        private async Task ListenForResults(IResultTracker<Dictionary<int, int>> it)
        {
            try
            {
                while (!ctokensource.IsCancellationRequested)
                {
                    var result = await it.NextAsync().WithCancellation(ctokensource.Token);
                    HandleResult(result);
                }
                Log("handled cancellation flag");
                completed.SetResult(null);
            }
            catch (ComputationDisposedException)
            {
                // counts as normal termination
                Log("handled ComputationDisposedException");
                completed.SetResult(null);
            }
            catch (OperationCanceledException)
            {
                // counts as normal termination
                Log("handled OperationCanceledException");
                completed.SetResult(null);
            }
            catch (Exception e)
            {
                completed.SetResult(e);
                Fail("exception in ListenForResults: " + e);
            }
            finally
            {
                try
                {
                    Log("Disposing Iterator");
                    it.Dispose();
                }
                catch (Exception ee)
                {
                    Fail("exception while disposing iterator: " + ee);
                }
            }
        }
    }
}

#endif
