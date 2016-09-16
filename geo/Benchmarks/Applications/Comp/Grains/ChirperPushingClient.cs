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
    public class ChirperPushingClient : ChirperClient, IMessageObserver
    {

        public async override Task PerformWatch()
        {
            var startstamp = DateTime.UtcNow;

            try
            {
                // get initial state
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
                        TestMessageFreshness(endstamp, msg);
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


                // subscribe to diffs
                var o = await GrainClient.GrainFactory.CreateObjectReference<IMessageObserver>(this);
                await user.SubscribeToMessages(o);

                await Task.Delay(TimeSpan.FromSeconds(random.Next(10, 30))).WithCancellation(ctokenscource.Token);

                await user.UnsubscribeFromMessages(o);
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

        

        public void ReceiveMessage(UserMessage msg)
        {
            
        }
    }
}
