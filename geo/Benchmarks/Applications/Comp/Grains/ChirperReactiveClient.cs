using Comp.Interfaces;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GeoBenchmarks.Common;

namespace Comp.Grains
{
    public class ChirperReactiveClient : ChirperClient
    {

        public async override Task PerformWatch()
        {

            try
            {

                stopwatch.Restart();
            using (var rtimeline = GrainClient.GrainFactory.StartReactiveComputation(() => user.GetTimeline(1000000)))
            {

                    using (var ttimeline = rtimeline.GetResultTracker())
                    {

                            var ctss = new CancellationTokenSource();
                            ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));
                            var startstamp = DateTime.UtcNow;

                            while (!ctokenscource.IsCancellationRequested && !ctss.IsCancellationRequested)
                            {
                                stopwatch.Restart();
                                var timeline = await ttimeline.NextAsync(ctss.Token);
                                stopwatch.Stop();
                                var endstamp = DateTime.UtcNow;
                                var time = stopwatch.Elapsed;

                                if (ctss.IsCancellationRequested)
                                {
                                    return;
                                }

                                foreach (var msg in timeline.Posts)
                                {
                                    if (msg.Timestamp > startstamp)
                                    {
                                        TestMessageFreshness(endstamp, msg);
                                    }
                                }
                            }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(ref actionFailed);
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }
    }
}
