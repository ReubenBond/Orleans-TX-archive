using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Comp.Interfaces;
using Orleans;
using Orleans.Concurrency;

namespace Comp.Grains
{
    [Reentrant]
    public class ChirperUserGrain : Grain, IChirperUserGrain
    {

        Dictionary<DateTime, UserMessage> Messages = new Dictionary<DateTime, UserMessage>();
        HashSet<string> Follows = new HashSet<string>();


        /// <summary>
        /// Add given user to the subscription list
        /// </summary>
        public Task Follow(string userName)
        {
            Follows.Add(userName);
            return TaskDone.Done;
        }


        /// <summary>
        /// Remove given user from the subscription list
        /// </summary>
        public Task Unfollow(string userName)
        {
            Follows.Remove(userName);
            return TaskDone.Done;
        }


        /// <summary>
        /// Post given text as a message
        /// </summary>
        public Task Post(DateTime id, string text)
        {
            Messages.Add(id, new UserMessage(id, text, this.GetPrimaryKeyString()));
            return TaskDone.Done;
        }


        public Task<bool> Unpost(DateTime time)
        {
            return Task.FromResult(Messages.Remove(time));
        }


        /// <summary>
        ///  Get range amount of messages posted by this user
        /// </summary>
        public Task<List<UserMessage>> GetMessages(DateTime from)
        {
            return Task.FromResult(
                Messages.Where(kvp => kvp.Key >= from).Select(kvp => kvp.Value).Take(500).ToList());
        }

        /// <summary>
        /// Get messages from all the user its subscriptions,
        /// combine them with its own messages,
        /// sort by timestamp and return the first limit number.
        /// </summary>
        public async Task<Timeline> GetTimeline(DateTime from)
        {
            // i) request a number of messages from each subscription
            var Tasks = Follows.Select(UserName =>
            {
                IChirperUserGrain user = GrainFactory.GetGrain<IChirperUserGrain>(UserName);
                return user.GetMessages(from);
            }).ToList();

            // ii) request our own messages
            Tasks.Add(GetMessages(from));

            // iii) await for all the messages and flatten them
            List<UserMessage> Msgs = (await Task.WhenAll(Tasks)).SelectMany((x) => x).ToList();

            // iv) order by Timestamp and take the first <limit> messages
            return new Timeline(Msgs.OrderBy((m) => m.Id).Take(500).ToList());
        }

        public Task SubscribeToMessages(IMessageObserver observer)
        {
            //MessageObservers.Add(observer);
            return TaskDone.Done;
        }

        public Task UnsubscribeFromMessages(IMessageObserver observer)
        {
            //MessageObservers.Remove(observer);
            return TaskDone.Done;
        }
    }
}