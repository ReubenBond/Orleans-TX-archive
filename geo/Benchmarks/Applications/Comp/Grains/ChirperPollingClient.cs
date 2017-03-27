using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Grains
{
    public class ChirperPollingClient : ChirperClient
    {
        public override bool IsPushBased { get { return false; } }

        public async override Task PerformWatch()
        {
            var observed = new HashSet<DateTime>();
            var ctss = new CancellationTokenSource();
            ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));

            // get initial timeline
            Start("first");
            try
            {
                stopwatch.Restart();
                var timeline = await user.GetTimeline(FromDate);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time, "first");

                PrintTimelineStats(timeline, "first");

                foreach (var msg in timeline.Posts)
                {
                    observed.Add(msg.Id);
                }
            }
            catch (Exception e)
            {
                Fail("first", e.ToString());
                return;
            }

            while (! (token.IsCancellationRequested || ctss.IsCancellationRequested))
            {
                var pollinterval = TimeSpan.FromMilliseconds(parameters.pollinterval);
                try
                {
                    // wait
                    await Task.Delay(pollinterval, ctss.Token);

                    if (token.IsCancellationRequested || ctss.IsCancellationRequested)
                        break;

                    // get timeline
                    Start("poll");
                    try
                    {
                        stopwatch.Restart();
                        var timeline2 = await user.GetTimeline(FromDate);
                        stopwatch.Stop();
                        var endstamp = DateTime.UtcNow;
                        var time = stopwatch.Elapsed;
                        var success = TestResponseLatency(time, "poll");

                        PrintTimelineStats(timeline2, "poll");

                        if (!success)
                            break;

                        // check if there are any unobserved messages and see if they are satisfying
                        foreach (var msg in timeline2.Posts)
                        {
                            if (!observed.Contains(msg.Id))
                            {
                                observed.Add(msg.Id);
                                TestMessageFreshness(endstamp, msg);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Fail("poll", e.ToString());
                        return;
                    }

                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}
