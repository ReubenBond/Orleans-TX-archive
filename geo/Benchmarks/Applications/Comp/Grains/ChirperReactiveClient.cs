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
#if OnReactiveBranch

    public class ChirperReactiveClient : ChirperClient
    {

        public async override Task PerformWatch()
        {

            try
            {
                var observed = new HashSet<Guid>();
                stopwatch.Restart();
                using (var rtimeline = GrainClient.GrainFactory.StartReactiveComputation(() => user.GetTimeline(1000000)))
                {
                    using (var ttimeline = rtimeline.GetResultTracker())
                    {
                        var ctss = new CancellationTokenSource();
                        ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));

                        var timeline = await ttimeline.NextAsync(ctss.Token);
                        foreach (var msg in timeline.Posts)
                        {
                            observed.Add(msg.MessageId);
                        }

                        while (!ctokenscource.IsCancellationRequested && !ctss.IsCancellationRequested)
                        {
                            stopwatch.Restart();
                            timeline = await ttimeline.NextAsync(ctss.Token);
                            stopwatch.Stop();
                            var endstamp = DateTime.UtcNow;
                            var time = stopwatch.Elapsed;

                            foreach (var msg in timeline.Posts)
                            {
                                if (!observed.Contains(msg.MessageId))
                                {
                                    observed.Add(msg.MessageId);
                                    TestMessageFreshness(endstamp, msg);
                                }
                            }

                            if (ctss.IsCancellationRequested)
                            {
                                return;
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }
    }
#endif
}
