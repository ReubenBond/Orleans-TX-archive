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
    public class ChirperPushingClient : ChirperClient
    {

        public async override Task PerformWatch()
        {

            try
            {
                // get initial state
                Start("first");
                stopwatch.Restart();
                var timeline = await user.GetTimeline(FromDate);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time, "first");
            }
            catch (Exception e)
            {
                Fail("first", e.ToString());
                return;
            }

            var receiver = new Receiver() { Parent = this };
            var o = await GrainClient.GrainFactory.CreateObjectReference<IMessageObserver>(receiver);

            try
            {
                // subscribe to diffs
                Start("subscribe");
                stopwatch.Restart();
                await user.SubscribeToMessages(o);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time, "subscribe");
            }
            catch (Exception e)
            {
                Fail("subscribe", e.ToString());
                return;
            }

            try
            {
                // wait
                await Task.Delay(TimeSpan.FromSeconds(random.Next(10, 30))).WithCancellation(ctokenscource.Token);
            }
            catch (OperationCanceledException)
            {
            }

            receiver.Done = true;

            try
            {
                // unsubscribe
                Start("unsubscribe");
                stopwatch.Restart();
                await user.UnsubscribeFromMessages(o);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time, "unsubscribe");
            }
            catch (Exception e)
            {
                Fail("unsubscribe", e.ToString());
                return;
            }
        }

        private class Receiver : IMessageObserver
        {

            public ChirperPushingClient Parent;
            public bool Done;

            public void ReceiveMessage(UserMessage msg)
            {
                if (!Done)
                    Parent.TestMessageFreshness(DateTime.UtcNow, msg);
            }
        }

    }


}