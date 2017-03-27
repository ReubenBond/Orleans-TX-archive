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

        public override bool IsPushBased { get { return false; } }


        public async override Task PerformWatch()
        {
            try
            {
                var observed = new HashSet<DateTime>();
                Start("rcomp");
                stopwatch.Restart();
                using (var rtimeline = GrainClient.GrainFactory.StartReactiveComputation(() => user.GetTimeline(FromDate)))
                {
                    using (var ttimeline = rtimeline.GetResultTracker())
                    {
                        var ctss = new CancellationTokenSource();
                        ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));

                        Comp.Interfaces.Timeline timeline;

                        try
                        {
                            // get original version of timeline
                            // get initial timeline
                            timeline = await ttimeline.NextAsync(ctss.Token);
                            stopwatch.Stop();

                            var time = stopwatch.Elapsed;
                            TestResponseLatency(time, "rcomp");

                            PrintTimelineStats(timeline, "rcomp");
                        }
                        catch (OperationCanceledException e)
                        {
                            Fail("rcomp", "timeout-canceled");
                            return;
                        }
                        catch (Exception e)
                        {
                            Fail("rcomp", e.ToString());
                            return;
                        }

                        foreach (var msg in timeline.Posts)
                        {
                            observed.Add(msg.Id);
                        }

                        while (!token.IsCancellationRequested && !ctss.IsCancellationRequested)
                        {
                            try
                            {
                                Start("next");
                                stopwatch.Restart();
                                timeline = await ttimeline.NextAsync(ctss.Token);
                                stopwatch.Stop();
                                var endstamp = DateTime.UtcNow;
                                Finish("next", (long) stopwatch.Elapsed.TotalMilliseconds);

                                PrintTimelineStats(timeline, "next");

                                foreach (var msg in timeline.Posts)
                                {
                                    if (!observed.Contains(msg.Id))
                                    {
                                        observed.Add(msg.Id);
                                        TestMessageFreshness(endstamp, msg);
                                    }
                                }

                                if (ctss.IsCancellationRequested)
                                {
                                    return;
                                }
                            }
                            catch (OperationCanceledException)
                            {
                                stopwatch.Stop();
                                Finish("next", (long) stopwatch.Elapsed.TotalMilliseconds);
                                return;
                            }
                            catch (Exception e)
                            {
                                Fail("next", e.ToString());
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Fail("rcomp", e.ToString());
            }
        }
    }
#endif
}
