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
    /// <summary>
    /// The base class for all chirper clients.
    /// </summary>
    public abstract class ChirperClient : IChirperClient
    {
        protected IChirperUserGrain user;
        string[] users;

        List<string> following = new List<string>();
        List<DateTime> postIds = new List<DateTime>();

        protected Stopwatch stopwatch;

        protected Random random;
        protected volatile int aactionStarted;
        protected volatile int aactionFinished;
        protected volatile int aactionFailed;
        protected CancellationToken token;
        protected int number;

        protected ChirperParameters parameters;

        public Task Task { get; private set; }

        public Action<string> MTracer { get; private set; }
        public Action<string> Tracer { get; private set; }

        private static Action<string> nulltracer = (s) => { };

        public int GetActionStarted()
        {
            return aactionStarted;
        }

        public int GetActionFinished()
        {
            return aactionFinished;
        }

        public int GetActionFailed()
        {
            return aactionFailed;
        }

        protected void Start(string msg)
        {
            MTracer($"{msg} Start");
            Interlocked.Increment(ref aactionStarted);
        }
        protected void Fail(string msg, string details = "")
        {
            MTracer($"{msg} Fail {details}");
            Interlocked.Increment(ref aactionFailed);
        }

        protected void Finish(string msg, long milliseconds)
        {
            MTracer($"{msg} Finish {milliseconds}");
            Interlocked.Increment(ref aactionFinished);
        }

        public void Initialize(string username, string[] users, Random random, ChirperParameters parameters, Action<string> tracer, CancellationToken token)
        {
            this.user = GrainClient.GrainFactory.GetGrain<IChirperUserGrain>(username);
            this.random = random;
            this.users = users;
            this.stopwatch = new Stopwatch();
            this.parameters = parameters;
            this.token = token;
            this.Tracer = tracer;

            this.MTracer = parameters.trace.Contains("M") ? tracer : nulltracer;

            Task = Task.Factory.StartNew(() => Start());
        }

        public async Task Start()
        {
            MTracer("ClientStart");

            while (!token.IsCancellationRequested)
            {
                await PerformAction();
            }

            MTracer("ClientStop");

        }




        public Task PerformAction()
        {
            // TODO: distribution?
            var i = random.Next(11);

            try
            {
                switch (i)
                {
                    case 0:
                    case 1:
                    case 10:
                        MTracer("PerformFollow--------------");
                        return PerformFollow();
                    case 2:
                        MTracer("PerformUnfollow------------");
                        return PerformUnfollow();
                    case 3:
                    case 4:
                    case 5:
                        MTracer("PerformPost----------------");
                        return PerformPost();
                    case 6:
                        MTracer("PerformDeletePost----------");
                        return PerformDeletePost();
                    case 7:
                    case 8:
                    case 9:
                        MTracer("PerformWatch---------------");
                        return PerformWatch();
                    default:
                        throw new Exception("Illegal Chirper Action");
                }
            }
            catch (Exception e)
            {
                MTracer($"Exception in Perform: {e}");
                return Task.Delay(5000); // don't go crazy looping
            }
        }

        public abstract Task PerformWatch();

        public abstract bool IsPushBased { get; }

        private int biasedChoice(int range)
        {
            var next = random.Next(range);
            while (next > 0 && (random.Next(100) < parameters.bias))
                next = next / 2;
            return next;
        }

        public async Task PerformFollow()
        {
            try
            {
                if (users.Length == 0)
                    return;

                var idx = biasedChoice(users.Length);
                var toFollow = users[idx];

                Start("Follow");
                stopwatch.Restart();
                await user.Follow(toFollow, IsPushBased);
                stopwatch.Stop();
                following.Add(toFollow);
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Finish("Follow", time);
                }
                else
                {
                    Fail("Follow", $"timeout {time}");
                }
            }
            catch (Exception e)
            {
                Fail("Follow", e.ToString());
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

                Start("Unfollow");
                stopwatch.Restart();
                await user.Unfollow(toUnfollow, IsPushBased);
                stopwatch.Stop();
                following.Remove(toUnfollow);
                
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Finish("Unfollow", time);
                }
                else
                {
                    Fail("Unfollow", $"timeout {time}");
                }
            }
            catch (Exception e)
            {
                Fail("Unfollow", e.ToString());
            }
        }


        public async Task PerformPost()
        {
            var mintimeforpost = Task.Delay(100);
            try
            {
                var text = RandomString(random.Next(50,200));
                Start("Post");
                DateTime id;
                while(true)
                { 
                    id = DateTime.UtcNow;
                    if (!postIds.Contains(id))
                        break;
                    await Task.Delay(10);
                }
                stopwatch.Restart();
                await user.Post(id, text);
                stopwatch.Stop();
                postIds.Add(id);
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Finish("Post", time);
                }
                else
                {
                    Fail("Post", $"timeout {time}");
                }
            }
            catch (Exception e)
            {
                Fail("Post", e.ToString());
            }
            await mintimeforpost;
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
                Start("Delete");
                stopwatch.Restart();
                await user.Unpost(id);
                stopwatch.Stop();
                var time = stopwatch.ElapsedMilliseconds;
                if (time < 1000)
                {
                    Finish("Delete", time);
                }
                else
                {
                    Fail("Delete", $"timeout {time}");
                }
            }
            catch (Exception e)
            {
                Fail("Delete", e.ToString());
            }
        }

        protected bool TestResponseLatency(TimeSpan time, string msg)
        {
            var timeMs = time.TotalMilliseconds;
            if (time.TotalMilliseconds < 1000)
            {
                Finish(msg, (long) timeMs);
                return true;
            }
            else
            {
                Fail(msg, $"timeout {timeMs}");
                return false;
            }
        }

        protected void TestMessageFreshness(DateTime endstamp, UserMessage msg)
        {
            Start("freshness");
            var time = (endstamp - msg.Id).TotalMilliseconds;
            if (endstamp - msg.Id < TimeSpan.FromSeconds(1))
            {
                Finish("freshness", (long) time);
            }
            else
            {
                Fail("freshness", time.ToString());
            }
        }


        public string RandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }


        protected static DateTime FromDate = new DateTime(2000, 1, 1); // random fixed starting point for queries

        protected void PrintTimelineStats(Timeline timeline, string which)
        {
            if (parameters.trace.Contains("C"))
            {
                var distinctusers = timeline.Posts.Select(msg => msg.Username).Distinct().Count();
                var totalchars = timeline.Posts.Aggregate(0, (sum, msg) => sum += msg.Text.Length);
                Tracer($"timeline [{which}]: {timeline.Posts.Count} messages from {distinctusers} users, total {totalchars} chars");
            }
        }

    }







}
