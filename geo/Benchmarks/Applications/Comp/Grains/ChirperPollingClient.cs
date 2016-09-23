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

        public async override Task PerformWatch()
        {
            var observed = new HashSet<Guid>();
            var ctss = new CancellationTokenSource();
            ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));

            // get initial timeline
            Interlocked.Increment(ref actionStarted);
            stopwatch.Restart();
            var timeline = await user.GetTimeline(1000000);
            stopwatch.Stop();
            var time = stopwatch.Elapsed;
            TestResponseLatency(time);

            foreach (var msg in timeline.Posts)
            {
                observed.Add(msg.MessageId);
            } 

            while (!ctokenscource.IsCancellationRequested && !ctss.IsCancellationRequested)
            {
                try
                {
                    // get timeline
                    Interlocked.Increment(ref actionStarted);
                    stopwatch.Restart();
                    var timeline2 = await user.GetTimeline(1000000);
                    stopwatch.Stop();
                    var endstamp = DateTime.UtcNow;
                    time = stopwatch.Elapsed;
                    TestResponseLatency(time);

                    // check if there are any unobserved messages and see if they are satisfying
                    foreach (var msg in timeline.Posts)
                    {
                        if (!observed.Contains(msg.MessageId))
                        {
                            observed.Add(msg.MessageId);
                            TestMessageFreshness(endstamp, msg);
                        }
                    }

                    // wait
                    await Task.Delay(TimeSpan.FromMilliseconds(parameters.pollinterval));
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
    }
}
