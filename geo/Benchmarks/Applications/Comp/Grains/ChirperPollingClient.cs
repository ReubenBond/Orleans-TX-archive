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
            var ctss = new CancellationTokenSource();
            ctss.CancelAfter(TimeSpan.FromSeconds(random.Next(10, 30)));
            var startstamp = DateTime.UtcNow;

            while (!ctokenscource.IsCancellationRequested && !ctss.IsCancellationRequested)
            {
                try
                {        
                    stopwatch.Restart();
                    var ttimeline = user.GetTimeline(1000000);
                    var tfollowers = user.GetFollowersList();
                    var timeline = await ttimeline;
                    var followers = await tfollowers;
                    stopwatch.Stop();
                    var endstamp = DateTime.UtcNow;
                    var time = stopwatch.Elapsed;

                    foreach (var msg in timeline.Posts)
                    {
                        if (msg.Timestamp > startstamp)
                        {
                            Interlocked.Increment(ref actionStarted);
                            if (endstamp - msg.Timestamp < TimeSpan.FromSeconds(1))
                            {
                                Interlocked.Increment(ref actionFinished);
                            } else
                            {
                                Interlocked.Increment(ref actionFailed);
                            }
                        }
                    }

                    if (time.TotalMilliseconds < 1000)
                    {
                        Interlocked.Increment(ref actionFinished);
                    }
                    else
                    {
                        Interlocked.Increment(ref actionFailed);
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(parameters.pollinterval));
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
}
