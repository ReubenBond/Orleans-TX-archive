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

                using (var rfollowers = GrainClient.GrainFactory.StartReactiveComputation(() => user.GetFollowersList()))
                {
                    using (var ttimeline = rtimeline.GetResultTracker())
                    {
                        using (var tfollowers = rfollowers.GetResultTracker())
                        {

                            var ctss = new CancellationTokenSource();
                            ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));
                            var startstamp = DateTime.UtcNow;

                            while (!ctokenscource.IsCancellationRequested && !ctss.IsCancellationRequested)
                            {
                                
                                    stopwatch.Restart();
                                    var timeline = await ttimeline.NextAsync();
                                    var followers = await tfollowers.NextAsync();
                                    stopwatch.Stop();
                                    var endstamp = DateTime.UtcNow;
                                    var time = stopwatch.Elapsed;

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
