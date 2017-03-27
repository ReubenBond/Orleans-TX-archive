using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;
using Orleans.Concurrency;
using Orleans.Reactive;

namespace Comp.Grains
{
    [Reentrant]
    public class ChirperUserGrain : Grain, IChirperUserGrain, IMessageObserver
    {

        Dictionary<DateTime, UserMessage> Messages = new Dictionary<DateTime, UserMessage>();
        HashSet<string> Follows = new HashSet<string>();

        Dictionary<ITimelineObserver, IResultTracker<Timeline>> TimelineObservers = new Dictionary<ITimelineObserver, IResultTracker<Timeline>>();

        HashSet<IMessageObserver> MessageObservers = new HashSet<IMessageObserver>();
        HashSet<IMessageObserver> FollowerObservers = new HashSet<IMessageObserver>();

        HashSet<IMessageObserver> FollowedBy = new HashSet<IMessageObserver>();

        /// <summary>
        /// Add given user to the subscription list
        /// </summary>
        public Task Follow(string userName, bool push)
        {
            Follows.Add(userName);

            if (push)
            {
                var f = GrainFactory.GetGrain<IChirperUserGrain>(userName);
                return f.SubscribeToMessages(this, true);
            }
            else
                return TaskDone.Done;
        }


        /// <summary>
        /// Remove given user from the subscription list
        /// </summary>
        public Task Unfollow(string userName, bool push)
        {
            Follows.Remove(userName);
            if (push)
            {
                var f = GrainFactory.GetGrain<IChirperUserGrain>(userName);
                return f.UnsubscribeFromMessages(this, true);
            }
            else
                return TaskDone.Done;
        }


        /// <summary>
        /// Post given text as a message
        /// </summary>
        public Task Post(DateTime id, string text)
        {
            var msg = new UserMessage(id, text, this.GetPrimaryKeyString());

            Messages.Add(id, msg);

            foreach (var o in MessageObservers)
                o.ReceiveMessage(msg);
            foreach (var o in FollowerObservers)
                o.ReceiveMessage(msg);

            return TaskDone.Done;
        }


        public Task<bool> Unpost(DateTime time)
        {
            return Task.FromResult(Messages.Remove(time));
        }


        ///// <summary>
        /////  Get range amount of messages posted by this user
        ///// </summary>
        //public Task<List<UserMessage>> GetMessages(DateTime from)
        //{
        //    return Task.FromResult(
        //        Messages.Where(kvp => kvp.Key >= from).Select(kvp => kvp.Value).Take(500).ToList());
        //}

        /// <summary>
        ///  Get range amount of messages posted by this user
        /// </summary>
        public Task<List<UserMessage>> GetMessages()
        {
            return Task.FromResult(
                Messages.Select(kvp => kvp.Value).Take(500).ToList());
        }

        ///// <summary>
        ///// Get messages from all the user its subscriptions,
        ///// combine them with its own messages,
        ///// sort by timestamp and return the first limit number.
        ///// </summary>
        //public async Task<Timeline> GetTimeline(DateTime from)
        //{
        //    // i) request a number of messages from each subscription
        //    var Tasks = Follows.Select(UserName =>
        //    {
        //        IChirperUserGrain user = GrainFactory.GetGrain<IChirperUserGrain>(UserName);
        //        return user.GetMessages(from);
        //    }).ToList();

        //    // ii) request our own messages
        //    Tasks.Add(GetMessages(from));

        //    // iii) await for all the messages and flatten them
        //    List<UserMessage> Msgs = (await Task.WhenAll(Tasks)).SelectMany((x) => x).ToList();

        //    // iv) order by Timestamp and take the first <limit> messages
        //    return new Timeline(Msgs.OrderBy((m) => m.Id).Take(500).ToList());
        //}

        /// <summary>
        /// Get messages from all the user its subscriptions,
        /// combine them with its own messages,
        /// sort by timestamp and return the first limit number.
        /// </summary>
        public async Task<Timeline> GetTimeline()
        {
            // i) request a number of messages from each subscription
            var Tasks = Follows.Select(UserName =>
            {
                IChirperUserGrain user = GrainFactory.GetGrain<IChirperUserGrain>(UserName);
                return user.GetMessages();
            }).ToList();

            // ii) request our own messages
            Tasks.Add(GetMessages());

            // iii) await for all the messages and flatten them
            List<UserMessage> Msgs = (await Task.WhenAll(Tasks)).SelectMany((x) => x).ToList();

            // iv) order by Timestamp and take the first <limit> messages
            return new Timeline(Msgs.OrderBy((m) => m.Id).Take(500).ToList());
        }

        public async Task SubscribeToMessages(IMessageObserver observer, bool isFollower)
        {

            if (isFollower)
            {
                FollowerObservers.Add(observer);
            }
            else
            {
                bool isFirst = MessageObservers.Count == 0;
                MessageObservers.Add(observer);
                if (isFirst)
                {
                    var tasks = new List<Task>();
                    foreach (var f in Follows)
                        tasks.Add(GrainFactory.GetGrain<IChirperUserGrain>(f).SubscribeToMessages(this, true));
                    await Task.WhenAll(tasks);
                }
            }
        }

        public async Task UnsubscribeFromMessages(IMessageObserver observer, bool isFollower)
        {
            if (isFollower)
            {
                FollowerObservers.Remove(observer);
            }
            else
            {
                MessageObservers.Remove(observer);
                if (MessageObservers.Count == 0)
                {
                    var tasks = new List<Task>();
                    foreach (var f in Follows)
                        tasks.Add(GrainFactory.GetGrain<IChirperUserGrain>(f).UnsubscribeFromMessages(this, true));
                    await Task.WhenAll(tasks);
                }
            }
        }

        IReactiveComputation<Timeline> tlcomp;

        public async Task<Timeline> SubscribeToTimeline(ITimelineObserver observer, DateTime from)
        {
            if (tlcomp == null)
            {
                tlcomp = GrainFactory.StartReactiveComputation(() => GetTimeline());
            }

            var rt = tlcomp.GetResultTracker();

            var result = await rt.NextAsync();

            PropagateTimeline(observer, rt).Ignore();

            TimelineObservers.Add(observer, rt);

            return result;
        }

        private async Task PropagateTimeline(ITimelineObserver observer, IResultTracker<Timeline> tracker)
        {
            try
            {
                while (!tracker.IsTerminated)
                {
                    var result = await tracker.NextAsync();

                    observer.ReceiveTimeline(result);
                }
            }
            catch (ObjectDisposedException) { }
            catch (ComputationDisposedException) { }
        }


        public Task UnsubscribeFromTimeline(ITimelineObserver observer)
        {
            var rt = TimelineObservers[observer];

            rt.Dispose();

            TimelineObservers.Remove(observer);

            if (TimelineObservers.Count == 0 && tlcomp != null)
            {
                tlcomp.Dispose();
                tlcomp = null;
            }

            return TaskDone.Done;
        }

        public void ReceiveMessage(UserMessage msg)
        {
            foreach (var o in MessageObservers)
                o.ReceiveMessage(msg);
        }
    }
}