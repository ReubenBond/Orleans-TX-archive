using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Concurrent;
using Orleans;
using Comp.Interfaces;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json.Converters;
using Comp.Benchmarks;

namespace Comp.Benchmarks
{
    class ChirperScenario<Client> : IScenario where Client : IChirperClient, new()
    {
        public ChirperParameters parameters;

        public string JsonParameters
        {
            get { return JsonConvert.SerializeObject(parameters); }
        }

        private Task silokilltask = null;

        public ChirperScenario(ChirperParameters parameters, int? seed = null)
        {
            // randomize if no seed explicitly specified
            if (parameters.randomseed == 0)
            {
                if (!seed.HasValue)
                    seed = new Random().Next();

                parameters.randomseed = new Random(seed.Value + parameters.randomseedoffset).Next();
            }

            this.parameters = parameters;
        }

        public string Name
        {
            get { return parameters.ToString(); }
        }

        public int NumRobots
        {
            get { return parameters.robots; }
        }


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            context.Trace($"Starting {parameters.robots} Clients at {DateTime.UtcNow}...");

            var clienttasks = new Task<string>[parameters.robots];
            for (int i = 0; i < clienttasks.Length; i++)
                clienttasks[i] = context.RunRobot(i);

            await Task.WhenAll(clienttasks);

            context.Trace("Clients are Done.");

            var jresults = new ThroughputResult[clienttasks.Length];
            var vectorlength = int.MaxValue;
            for (int i = 0; i < clienttasks.Length; i++)
            {
                var json = clienttasks[i].Result;
                try
                {
                    var r = JsonConvert.DeserializeObject<ThroughputResult>(json);
                    jresults[i] = r;
                    if (r.numclients.Length < vectorlength)
                        vectorlength = r.numclients.Length;

                    if (r.numclients.Length != r.started.Length
                        || r.numclients.Length != r.finished.Length
                          || r.numclients.Length != r.failed.Length)
                    {
                        context.Trace("inconsistent result for robot " + json);
                        return "error";
                    }

                }
                catch (Exception)
                {
                    context.Trace("robot failed with " + json);
                    return "error";
                }
            }

            long[] finishedall = new long[vectorlength];
            long[] startedall = new long[vectorlength];
            long[] failedall = new long[vectorlength];
            long[] clientall = new long[vectorlength];

            for (int i = 0; i < clienttasks.Length; i++)
            {
                var response = jresults[i];
                for (int j = 0; j < vectorlength; j++)
                {
                    finishedall[j] += response.finished[j];
                    startedall[j] += response.started[j];
                    failedall[j] += response.failed[j];
                    clientall[j] += response.numclients[j];
                }
            }

            context.Trace("Results parsed.");

            // calculate the sliding windows
            var start = 0;
            var windows = new long[finishedall.Length - parameters.throughputwindow];
            var clients = new long[finishedall.Length - parameters.throughputwindow];
            for (int end = parameters.throughputwindow; end < finishedall.Length; end++)
            {
                var idx = end - parameters.throughputwindow;
                windows[idx] = finishedall[end] - finishedall[start];
                clients[idx] = 0;
                for (var t = start; t < end; t++)
                {
                    clients[idx] += clientall[t];
                }
                clients[idx] = clients[idx] / parameters.throughputwindow;
                start++;
            }

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);
            results["throughput"] = JToken.FromObject(windows);
            results["clients"] = JToken.FromObject(clients);
            results["clientsall"] = JToken.FromObject(clientall);
            results["failed"] = JToken.FromObject(failedall);
            results["finished"] = JToken.FromObject(finishedall);
            results["started"] = JToken.FromObject(startedall);

            // wait before starting the next scenario
            await Task.Delay(parameters.delay);

           
            return results.ToString();
        }

        private static Action<string> MakeClientTracer(IRobotContext context, string userid)
        {
            return (s) => context.Trace($" client{userid}: {s}");
        }

        public async Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            try
            {
                var users = new List<string>();
                var random = new Random(number ^ parameters.randomseed);
                var clients = new List<IChirperClient>(parameters.maxclients);
                var runningclients = 0;
                var ticks = 0;
                var endticks = 0;
                var reqstarted = new List<long[]>();
                var reqfinished = new List<long[]>();
                var reqfailed = new List<long[]>();
                var numclients = new List<long>();
                var dotracing = parameters.trace.Contains("M");

                var cts = new CancellationTokenSource();
                var tcs = new TaskCompletionSource<bool>();

                if (parameters.startclients == 0)
                {
                    parameters.startclients = 1;
                }

                Action<int> startclient = (nr) =>
                {
                    var client = new Client();
                    var userid = GetUserid(number, nr);
                    lock (clients)
                    {
                        if (!cts.IsCancellationRequested)
                        {
                            client.Initialize(userid, users.ToArray(), random, parameters, MakeClientTracer(context, userid), cts.Token);
                            clients.Add(client);
                        }
                    }
                    // add all robots from up to two steps back
                    if (nr > 2)
                        lock (users)
                            for (int i = 0; i < parameters.robots; i++)
                                users.Add(GetUserid(i, nr));
                };


                context.Trace("RobotStart");

                // start initial clients


                for (var i = 0; i < parameters.startclients; i++)
                {
                    startclient(runningclients++);
                }

                context.Trace("RobotRamp");

                // Timer that gets results from the mini-robots and starts new mini-robots
                using (var timer = new System.Threading.Timer((object ot) =>
                {

                    if (!tcs.Task.IsCompleted)
                    {
                        try
                        {
                            // Get the intermediate results from the mini-robots
                            lock (reqstarted)
                            {
                                ticks++;

                                // get results
                                var c = clients.Count;

                                var started = new long[c];
                                var finished = new long[c];
                                var failed = new long[c];

                                for (var i = 0; i < c; i++)
                                {
                                    started[i] = clients[i].GetActionStarted();
                                    finished[i] = clients[i].GetActionFinished();
                                    failed[i] = clients[i].GetActionFailed();
                                }

                                reqstarted.Add(started);
                                reqfinished.Add(finished);
                                reqfailed.Add(failed);
                                numclients.Add(c);
                            }


                            // start new clients if necessary
                            if (ticks > parameters.clientticks)
                            {

                                // End of scenario
                                if (runningclients > parameters.maxclients)
                                {
                                    if (endticks++ > parameters.endticks)
                                        tcs.TrySetResult(true);

                                    return;
                                }

                                var nr = Interlocked.Add(ref runningclients, parameters.stepclients) - parameters.stepclients;

                                // add and start the clients
                                context.Trace($"Adding new {parameters.stepclients} clients ({nr}..{nr + parameters.stepclients - 1})");

                                ticks = 0;

                                for (var i = 0; i < parameters.stepclients; i++)
                                {

                                    try
                                    {
                                        startclient(nr);
                                        nr++;
                                    }
                                    catch (Exception e)
                                    {
                                        context.Trace("RobotError while creating new client: " + e.ToString());
                                    }
                                }
                            }


                            // kill silo if we have reached limit
                            if (number == 0 && silokilltask == null &&
                                     parameters.silokill > 0 && parameters.silokill < runningclients)
                            {
                                context.Trace("Killing silo");
                                silokilltask = GrainClient.GrainFactory.GetGrain<IFailureGrain>(0).KillSilo();
                            }
                        }
                        catch (Exception e)
                        {
                            context.Trace("Caught exception in robot timer: " + e.ToString());
                            tcs.TrySetException(e);
                        }
                    }
                }))
                {
                    timer.Change(0, parameters.stepduration);

                    await tcs.Task.WithTimeout(parameters.EstimatedDuration() + TimeSpan.FromMinutes(7), "run ticks");

                    // initiate shutdown of the clients
                    lock (clients)
                    {
                        context.Trace($"RobotCancel {clients.Count} clients");

                        cts.Cancel();
                    }


                    // wait for all clients to be shut down
                    context.Trace($"RobotWait for {clients.Count} clients");
                    await Task.WhenAll(clients.Select(mr => mr.Task)).WithTimeout(TimeSpan.FromMinutes(3), "stop minirobots");

                    var finished = reqfinished.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray();
                    var failed = reqfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray();
                    var started = reqstarted.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray();

                    context.Trace($"RobotDone {clients.Count} clients {started.Length},{finished.Length},{failed.Length}");

                    // return aggregate results for each round
                    return JsonConvert.SerializeObject(new ThroughputResult
                    {
                        numclients = numclients.ToArray(),
                        finished = finished,
                        failed = failed,
                        started = started
                    });
                }
            }
            catch (Exception e)
            {
                context.Trace("RobotException " + e.ToString());
                throw e;
            }
        }

        private string GetUserid(int number, int nr)
        {
            return parameters.randomseed.ToString() + "R" + number.ToString() + "#" + nr;
        }
    }
}