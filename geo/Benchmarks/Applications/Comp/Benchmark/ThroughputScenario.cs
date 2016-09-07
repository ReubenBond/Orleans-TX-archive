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
    class ThroughputScenario<Client> : IScenario where Client : IClient, new()
    {
        public ThroughputParameters parameters;

        public string JsonParameters
        {
            get { return JsonConvert.SerializeObject(parameters); }
        }

        public ThroughputScenario(ThroughputParameters parameters, int? seed = null)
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
            get { return parameters.clients; }
        }


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {

            context.Trace("Starting " + parameters.clients + " Clients...");

            var clienttasks = new Task<string>[parameters.clients];
            for (int i = 0; i < clienttasks.Length; i++)
                clienttasks[i] = context.RunRobot(i);

            await Task.WhenAll(clienttasks);

            context.Trace("Clients are Done.");

            int[] finishedall = new int[10];
            int[] startedall = new int[10];
            int[] clientall = new int[10];
            

            


            for (int i = 0; i < clienttasks.Length; i++)
            {
                var json = clienttasks[i].Result;
                ThroughputResult response;
                try
                {
                    response = JsonConvert.DeserializeObject<ThroughputResult>(json);
                }
                catch (Exception e)
                {
                    //throw new Exception("Invalid response by client " + i + ": " + clienttasks[i].Result + "[" + e + "]");
                    context.Trace("robot failed with " + json);
                    break;
                }

                // aggregate the robots their results per turn
                var finished = response.finished.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray();
                var started = response.started.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray();

                if (i == 0)
                {
                    finishedall = finished;
                    startedall = started;
                    clientall = response.numclients.ToArray();
                }
                else
                {
                    for (int j = 0; j < finished.Length; j++)
                    {
                        finishedall[j] += finished[j];
                        startedall[j] += started[j];
                        clientall[j] += response.numclients[j];
                    }
                } 
            }


            // calculate the sliding windows
            var start = 0;
            var windows = new int[finishedall.Length - parameters.throughputwindow];
            var clients = new int[finishedall.Length - parameters.throughputwindow];
            for (int end = parameters.throughputwindow; end < finishedall.Length; end++)
            {
                var idx = end - parameters.throughputwindow;
                windows[idx] = finishedall[end] - startedall[start];
                clients[idx] = 0;
                for (var t = start; t < end; t++) {
                    clients[idx] += clientall[t];
                }
                clients[idx] = clients[idx] / parameters.throughputwindow;
                start++;
            }

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);
            results["throughput"] = JToken.FromObject(windows);
            results["clients"] = JToken.FromObject(clients);

            // we iterate to find a skip within up to twice the specified skip
            //int curskip = parameters.skip;

            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "mutation", context, mutationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);
            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "propagation", context, propagationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);

            return results.ToString();
        }


        public Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            try
            {
                var random = new Random(parameters.randomseed ^ parameters.randomseedoffset);
                var clients = new List<IClient>(parameters.maxclients);
                var runningclients = 0;
                var ticks = 0;
                var timer = new System.Timers.Timer(parameters.stepduration);

                var reqstarted = new List<int[]>();
                var reqfinished = new List<int[]>();
                var numclients = new List<int>();

                var tcs = new TaskCompletionSource<string>();

                timer.Elapsed += async (sender, e) =>
                {
                    ticks++;

                    // get results
                    var c = clients.Count;

                    var ftasks = new Task<int>[c];
                    var stasks = new Task<int>[c];

                    for (var i=0; i<clients.Count; i++)
                    {
                        ftasks[i] = clients[i].GetReqFinished();
                        stasks[i] = clients[i].GetReqStarted();
                    }

                    var finished = await Task.WhenAll(ftasks);
                    var started = await Task.WhenAll(stasks);

                    reqstarted.Add(started);
                    reqfinished.Add(finished);
                    numclients.Add(c);

                    // start new clients if necessary
                    if (ticks > parameters.clientticks)
                    {

                        if (runningclients >= parameters.maxclients)
                        {
                            context.Trace("Finished");
                            timer.Dispose();
                            tcs.SetResult(JsonConvert.SerializeObject(new ThroughputResult { numclients = numclients, finished = reqfinished, started = reqstarted }));
                            foreach(var cc in clients)
                            {
                                var t = cc.ShutDown();
                            }
                            return;
                        }
                        context.Trace("Adding new " + parameters.stepclients + " clients (" + runningclients + ")");
                        ticks = 0;
                        for (var i = 0; i < parameters.stepclients; i++)
                        {
                            runningclients++;
                            var deps = GetDependencies(parameters, random).ToArray();
                            var client = new Client();
                            var initresult = await client.Initialize(
                                   number,
                                   parameters,
                                   null,
                                   parameters,
                                   deps).ConfigureAwait(false);
                            clients.Add(client);
                            var task = client.ContinuousMutation();
                        }
                    }
                };
                timer.Start();
                return tcs.Task;
            }
            catch (Exception e)
            {
                throw e;
            }
        }


        public static List<IItemGrain> GetDependencies(BaseParameters parameters, Random random)
        {
            var deps = new List<IItemGrain>();
            for (int i = 0; i < parameters.deps; i++)
            {
                var depkey = random.Next(parameters.items);
                deps.Add(GrainClient.GrainFactory.GetGrain<IItemGrain>(parameters.randomseed + depkey));
            }
            return deps;
        }


    }
}
