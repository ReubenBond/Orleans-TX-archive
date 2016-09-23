using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Orleans;
using Comp.Interfaces;
using GeoBenchmarks.Common;
using System.Diagnostics;
using Comp.Benchmarks;
using System.Threading;

namespace Comp.Grains
{

    public abstract class ChirperClient : IChirperClient
    {
        protected IChirperUserGrain user;
        string[] users;

        List<string> following = new List<string>();
        List<Guid> postIds = new List<Guid>();

        protected Stopwatch stopwatch;

        protected Random random;
        protected volatile int actionStarted;
        protected volatile int actionFinished;
        protected volatile int actionFailed;
        protected CancellationTokenSource ctokenscource;
        protected int number;

        protected ChirperParameters parameters;


        public int GetActionStarted()
        {
            return actionStarted;
        }

        public int GetActionFinished()
        {
            return actionFinished;
        }

        public int GetActionFailed()
        {
            return actionFailed;
        }


        public Task Initialize(string username, string[] users, Random random, ChirperParameters parameters)
        {
            this.user = GrainClient.GrainFactory.GetGrain<IChirperUserGrain>(username);
            this.random = random;
            this.users = users;
            this.stopwatch = new Stopwatch();
            this.parameters = parameters;
            this.ctokenscource = new CancellationTokenSource();
            return TaskDone.Done;
        }

        public async Task Start()
        {
            while (!ctokenscource.IsCancellationRequested)
            {
                await PerformAction();
            }
        }

        public void Stop()
        {
            ctokenscource.Cancel();
        }



        public Task PerformAction()
        {
            // TODO: distribution?
            var i = random.Next(5);

            switch (i)
            {
                case 0:
                    return PerformWatch();
                case 1:
                    return PerformFollow();
                case 2:
                    return PerformUnfollow();
                case 3:
                    return PerformPost();
                case 4:
                    return PerformDeletePost();
                default:
                    throw new Exception("Illegal Chirper Action");
            }
        }

        public abstract Task PerformWatch();


        public async Task PerformFollow()
        {
            try
            {
                var idx = random.Next(users.Length);
                var toFollow = users[idx];

                Interlocked.Increment(ref actionStarted);
                stopwatch.Restart();
                await user.Follow(toFollow);
                stopwatch.Stop();
                following.Add(toFollow);
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Interlocked.Increment(ref actionFinished);
                }
                else
                {
                    Interlocked.Increment(ref actionFailed);
                }
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }



        public async Task PerformUnfollow()
        {
            try
            {
                // if we don't follow anyone yet, perform a follow action instead
                if (following.Count == 0)
                {
                    await PerformFollow();
                    return;
                }
                var idx = random.Next(following.Count);
                var toUnfollow = following[idx];

                Interlocked.Increment(ref actionStarted);
                stopwatch.Restart();
                await user.Unfollow(toUnfollow);
                stopwatch.Stop();
                following.Remove(toUnfollow);
                
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Interlocked.Increment(ref actionFinished);
                }
                else
                {
                    Interlocked.Increment(ref actionFailed);
                }
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }


        public async Task PerformPost()
        {
            try
            {
                var text = RandomString(2000);
                Interlocked.Increment(ref actionStarted);
                stopwatch.Restart();
                var guid = await user.PostText(text);
                stopwatch.Stop();
                postIds.Add(guid);
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Interlocked.Increment(ref actionFinished);
                }
                else
                {
                    Interlocked.Increment(ref actionFailed);
                }
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }

        public async Task PerformDeletePost()
        {
            try
            {
                // if we have no posts yet, do a post action instead
                if (postIds.Count == 0)
                {
                    await PerformPost();
                    return;
                }
                var idx = random.Next(postIds.Count);
                var id = postIds[idx];
                Interlocked.Increment(ref actionStarted);
                stopwatch.Restart();
                await user.DeleteText(id);
                stopwatch.Stop();
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Interlocked.Increment(ref actionFinished);
                }
                else
                {
                    Interlocked.Increment(ref actionFailed);
                }
            }
            catch (Exception)
            {
                Interlocked.Increment(ref actionFailed);
            }
        }

        protected void TestResponseLatency(TimeSpan time)
        {
            if (time.TotalMilliseconds < 1000)
            {
                Interlocked.Increment(ref actionFinished);
            }
            else
            {
                Interlocked.Increment(ref actionFailed);
            }
        }

        protected void TestMessageFreshness(DateTime endstamp, UserMessage msg)
        {
            Interlocked.Increment(ref actionStarted);
            if (endstamp - msg.Timestamp < TimeSpan.FromSeconds(1))
            {
                Interlocked.Increment(ref actionFinished);
            }
            else
            {
                Interlocked.Increment(ref actionFailed);
            }
        }


        public string RandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }


    }



    public class UserGrainState
    {
        public HashSet<string> Subscriptions { get; set; }
        public int ChunkNumber { get; set; }

    }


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


    }

    class MessageChunkGrainState
    {
        public List<ChirperUserGrain> Msgs { get; set; }
    }

    //[StorageProvider(ProviderName = "MemoryStore")]
    class MessageChunkGrain : Grain, IMessageChunkGrain
    {
        public static double MessageChunkSize = 10;
        List<UserMessage> Msgs;



        public Task<List<UserMessage>> getMessages()
        {
            return Task.FromResult(Msgs);
        }


        /// <summary>
        /// Add a message to the MessageList.
        /// </summary>
        /// <param name="message"></param>
        /// <returns>
        /// False if the message could not be added because the list was full,
        /// True otherwise.
        /// </returns>
        public Task<bool> AddMessage(UserMessage message)
        {
            if (Msgs.Count > MessageChunkSize)
            {
                return Task.FromResult(false);
            }
            Msgs.Add(message);
            //await WriteStateAsync();
            return Task.FromResult(true);
        }

        public async Task<bool> RemoveMessage(Guid messageId)
        {
            var removed = Msgs.RemoveAll(new Predicate<UserMessage>((msg) => msg.MessageId.Equals(messageId)));
            if (removed > 0)
            {
                return true;
            }
            return false;
        }



        public override Task OnActivateAsync()
        {
            if (Msgs == null)
            {
                Msgs = new List<UserMessage>();
            }
            return TaskDone.Done;
        }
    }

}
