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
    /*
     * 
     *   Original code used single grain and thus is susceptible to deadlock
     *   Once we fix the reactive computation scheduling we can try this again
     * 
     * 
    public class ChirperUserGrain : Grain, IChirperUserGrain
    {
        HashSet<string> Subscriptions;
        int ChunkNumber;
        IMessageChunkGrain CurrentChunk;
        public string Name { get; set; }

        public List<IMessageObserver> MessageObservers = new List<IMessageObserver>();


        /// <summary>
        /// Add given user to the subscription list
        /// </summary>
        public Task Follow(string userName)
        {
            Subscriptions.Add(userName);
            //return WriteStateAsync();
            return TaskDone.Done;
        }


        /// <summary>
        /// Remove given user from the subscription list
        /// </summary>
        public Task Unfollow(string userName)
        {
            Subscriptions.Remove(userName);
            //return WriteStateAsync();
            return TaskDone.Done;
        }


        /// <summary>
        /// Get the Users this user is subscribed to
        /// </summary>
        public Task<List<string>> GetFollowersList()
        {
            return Task.FromResult(Subscriptions.ToList());
        }


        /// <summary>
        ///  Get range amount of messages posted by this user
        /// </summary>
        public async Task<List<UserMessage>> GetMessages(int range)
        {
            var NoChunks = Math.Ceiling((double)range / MessageChunkGrain.MessageChunkSize);
            var Tasks = new List<Task<List<UserMessage>>>();
            for (int i = 0; i <= ChunkNumber; i++)
            {
                if (i > NoChunks) break;
                var chunkGrain = GrainFactory.GetGrain<IMessageChunkGrain>(Name + "." + i);
                Tasks.Add(chunkGrain.getMessages());
            }
            List<UserMessage> Msgs = (await Task.WhenAll(Tasks)).SelectMany(x => x).ToList();
            return Msgs;
        }


        /// <summary>
        /// Post given text as a message
        /// </summary>
        public async Task<Guid> PostText(string text)
        {
            //  add the message to the current chunk
            var msg = new UserMessage(text, Name);
            bool succeed = await CurrentChunk.AddMessage(msg);
            if (succeed) return msg.MessageId;

            // chunk was full, add new one and try again (only once, not recursive).
            await AddChunk();
            succeed = await CurrentChunk.AddMessage(msg);
            if (succeed) return msg.MessageId;
            return Guid.Empty;
        }

        public async Task<bool> DeleteText(Guid id)
        {
            for (int i = 0; i <= ChunkNumber; i++)
            {
                var chunkGrain = GrainFactory.GetGrain<IMessageChunkGrain>(Name + "." + i);
                var removed = await chunkGrain.RemoveMessage(id);
                if (removed) return true;
            }
            return false;
        }


        /// <summary>
        /// Get messages from all the user its subscriptions,
        /// combine them with its own messages,
        /// sort by timestamp and return the first limit number.
        /// </summary>
        public async Task<Timeline> GetTimeline(int limit)
        {
            // i) request a number of messages from each subscription
            var Tasks = Subscriptions.Select(UserName =>
            {
                IChirperUserGrain user = GrainFactory.GetGrain<IChirperUserGrain>(UserName);
                return user.GetMessages(limit);
            }).ToList();

            // ii) request your own messages
            Tasks.Add(GetMessages(limit));

            // iii) await for all the messages and flatten them
            List<UserMessage> Msgs = (await Task.WhenAll(Tasks)).SelectMany((x) => x).ToList();

            // iv) order by Timestamp and take the first <limit> messages
            return new Timeline(Msgs.OrderBy((m) => m.Timestamp).Take(limit).ToList());
        }

        public Task SubscribeToMessages(IMessageObserver observer)
        {
            MessageObservers.Add(observer);
            return TaskDone.Done;
        }

        public Task UnsubscribeFromMessages(IMessageObserver observer)
        {
            MessageObservers.Remove(observer);
            return TaskDone.Done;
        }


        /// <summary>
        /// "Create" a new chunk, by increment the ChunkNumber
        /// </summary>
        /// <returns></returns>
        private Task AddChunk()
        {
            ChunkNumber++;
            SetCurrentChunk();
            //return WriteStateAsync();
            return TaskDone.Done;
        }


        /// <summary>
        ///  Sets the CurrentChunk to the grain instance that belongs to the current ChunkNumber
        /// </summary>
        private void SetCurrentChunk()
        {
            CurrentChunk = GrainFactory.GetGrain<IMessageChunkGrain>(Name + "." + ChunkNumber);
        }

        public override Task OnActivateAsync()
        {
            // First time activating this grain instance
            if (Subscriptions == null)
            {
                Subscriptions = new HashSet<string>();
            }

            Name = this.GetPrimaryKeyString();
            SetCurrentChunk();
            return TaskDone.Done;
        }


    } */
}
