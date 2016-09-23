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
            var o = await GrainClient.GrainFactory.CreateObjectReference<IMessageObserver>(this);

            try
            {
                // get initial state
                Interlocked.Increment(ref actionStarted);
                stopwatch.Restart();
                var timeline = await user.GetTimeline(1000000);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time);

                // subscribe to diffs
                await user.SubscribeToMessages(o);

                // wait
                await Task.Delay(TimeSpan.FromSeconds(random.Next(10, 30))).WithCancellation(ctokenscource.Token);

                
            }
            catch (OperationCanceledException)
            {
                
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            } finally
            {

                // unsubscribe
                await user.UnsubscribeFromMessages(o);
            }
        }

        

        public void ReceiveMessage(UserMessage msg)
        {
            TestMessageFreshness(DateTime.UtcNow, msg);
        }
    }
}
