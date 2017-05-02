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

    public class ChirperReactiveObserverClient : ChirperClient
    {

        public override bool IsPushBased { get { return false; } }


        public HashSet<DateTime> Observed;

        public async override Task PerformWatch()
        {
            Observed = new HashSet<DateTime>();

            var receiver = new Receiver() { Parent = this };
            var o = await GrainClient.GrainFactory.CreateObjectReference<ITimelineObserver>(receiver);

            try
            {
                // subscribe to diffs
                Start("subscribe");
                stopwatch.Restart();
                var timeline = await user.SubscribeToTimeline(o, FromDate);
                stopwatch.Stop();
                var time = stopwatch.Elapsed;
                TestResponseLatency(time, "subscribe");

                PrintTimelineStats(timeline, "subscribe");

                foreach (var msg in timeline.Posts)
                {
                    lock (Observed)
                        Observed.Add(msg.Id);
                }
            }
            catch (Exception e)
            {
                Fail("subscribe", e.ToString());
                return;
            }

            try
            {
                // wait
                await Task.Delay(TimeSpan.FromSeconds(random.Next(10, 30))).WithCancellation(token);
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
                await user.UnsubscribeFromTimeline(o);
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

        private class Receiver : ITimelineObserver
        {

            public ChirperReactiveObserverClient Parent;
            public bool Done;

            public void ReceiveTimeline(Timeline t)
            {
                if (!Done)
                {
                    foreach (var msg in t.Posts)
                        lock (Parent.Observed)
                            if (!Parent.Observed.Contains(msg.Id))
                            {
                                Parent.TestMessageFreshness(DateTime.UtcNow, msg);
                                Parent.Observed.Add(msg.Id);
                            }

                    Parent.PrintTimelineStats(t, "next");
                }
            }
        }

    }

#endif

}