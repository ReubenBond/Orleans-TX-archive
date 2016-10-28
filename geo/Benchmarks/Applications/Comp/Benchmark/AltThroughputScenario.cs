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
    class AltThroughputScenario<Client> : IScenario where Client : IClient, new()
    {
        public ThroughputParameters parameters;

        public string JsonParameters
        {
            get { return JsonConvert.SerializeObject(parameters); }
        }

        public AltThroughputScenario(ThroughputParameters parameters, int? seed = null)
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

        public int Delay
        {
            get { return parameters.delay; }
        }


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            {
                context.Trace("Initialization Started (" + parameters.views + " views from " + parameters.robots + " robots)...");

                var robottasks = new Task<string>[parameters.robots];

                for (int i = 0; i < robottasks.Length; i++)
                    robottasks[i] = context.RunRobot(i, "init");

                await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(3), "init views");

                for (int i = 0; i < robottasks.Length; i++)
                    if (robottasks[i].Result != "ok")
                    {
                        context.Trace("robot " + i + " erroneous result: " + robottasks[i].Result);
                        throw new Exception("initialization failed");
                    }

                context.Trace("Initialization Done.");
            }

            await Task.Delay(parameters.delay / 4);

            context.Trace("Starting " + parameters.robots + " Clients...");

            var clienttasks = new Task<string>[parameters.robots];
            for (int i = 0; i < clienttasks.Length; i++)
                clienttasks[i] = context.RunRobot(i, "run");

            await Task.WhenAll(clienttasks);

            context.Trace("Clients are Done.");

            // to make compiler happy
            int[] finishedall = new int[0];
            int[] startedall = new int[0];
            int[] failedall = new int[0];
            int[] clientall = new int[0];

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

                if (i == 0)
                {
                    finishedall = response.finished;
                    startedall = response.started;
                    failedall = response.failed;
                    clientall = response.numclients;
                }
                else
                {
                    for (int j = 0; j < response.finished.Length; j++)
                    {
                        finishedall[j] += response.finished[j];
                    }
                    for (int j = 0; j < response.started.Length; j++)
                    {
                        startedall[j] += response.started[j];
                    }
                    for (int j = 0; j < response.failed.Length; j++)
                    {
                        failedall[j] += response.failed[j];
                    }
                    for (int j = 0; j < response.numclients.Length; j++)
                    {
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
            results["started"] = JToken.FromObject(startedall);
            results["clients"] = JToken.FromObject(clients);
            results["failed"] = JToken.FromObject(failedall);

            // wait before unloading
            await Task.Delay(parameters.delay / 4);

            {
                context.Trace("Unloading items...");

                var robottasks = new Task<string>[parameters.robots];

                for (int j = 0; j < robottasks.Length; j++)
                    robottasks[j] = context.RunRobot(j, "unload");

                await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(3), "shutdown views");

                for (int j = 0; j < robottasks.Length; j++)
                    if (robottasks[j].Result != "ok")
                    {
                        context.Trace("robot " + j + " erroneous result: " + robottasks[j].Result);
                        throw new Exception("Unloading failed");
                    }

                context.Trace("Unloading Done.");
            }

            // wait before starting the next scenario
            await Task.Delay(parameters.delay / 2);

            return results.ToString();
        }

        public Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            var random = new Random(number ^ parameters.randomseed);

            if (args == "init")
                return InitializeViewsAndItems(context, number);
            else if (args == "run")
                return RunRampUp(context, number).WithTimeout(parameters.EstimatedDuration() + TimeSpan.FromMinutes(10), "run ramp up");
            else if (args == "unload")
                return UnloadViewsAndItems(context, number);
            else
                return Task.FromResult("invalid arg");
        }

        private async Task<string> InitializeViewsAndItems(IRobotContext context, int number)
        {
            var random = new Random(number ^ parameters.randomseed);
            var views = new List<IClient>(parameters.maxclients);
            var viewdependencies = new List<IItemGrain[]>();

            context.Trace("creating " + parameters.views + " views");
            for (var i = 0; i < parameters.views; i++)
            {

                var deps = GetDependencies(parameters, random).ToArray();
                viewdependencies.Add(deps);
                var item = deps[random.Next(deps.Length)];

                try
                {
                    var client = GrainClient.GrainFactory.GetGrain<IClient>(parameters.randomseed + "#" + number.ToString() + "." + i.ToString(), "Comp.Benchmarks." + parameters.client + "Client");
                    views.Add(client);

                    var res = await client.Initialize(
                       number,
                       parameters,
                       deps).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    if (parameters.trace)
                    {
                        context.Trace("error creating client: " + e.ToString());
                    }
                }
                if (parameters.trace)
                {
                    context.Trace(parameters.randomseed + "#" + number.ToString() + "." + i.ToString() + "  created (" + i + ")");
                }
                //await Task.Delay(100);
            }
            context.Trace("views created!!");

            return "ok";
        }

        private async Task<string> UnloadViewsAndItems(IRobotContext context, int number)
        {
      
            return "ok";
        }

        public async Task<string> RunRampUp(IRobotContext context, int number)
        {
            try
            {
                var random = new Random(number ^ parameters.randomseed);
                var views = new List<IClient>(parameters.maxclients);
                var minirobots = new List<AltMiniRobot>(parameters.maxclients);
                var robotscreated = 0;
                var viewdependencies = new List<IItemGrain[]>();
                var ticks = 0;
                var reqstarted = new List<int[]>();
                var reqfinished = new List<int[]>();
                var reqfailed = new List<int[]>();
                var numclients = new List<int>();

                var tcs = new TaskCompletionSource<string>();

                // generate the views
                { 
                    context.Trace("creating " + parameters.views + " views");
                    for (var i = 0; i < parameters.views; i++)
                    {

                        var deps = GetDependencies(parameters, random).ToArray();
                        viewdependencies.Add(deps);
                        var item = deps[random.Next(deps.Length)];

                        try
                        {
                            var client = GrainClient.GrainFactory.GetGrain<IClient>(parameters.randomseed + "#" + number.ToString() + "." + i.ToString(), "Comp.Benchmarks." + parameters.client + "Client");
                            views.Add(client);
                        }
                        catch (Exception e)
                        {
                            if (parameters.trace)
                            {
                                context.Trace("error creating client: " + e.ToString());
                            }
                        }
                        if (parameters.trace)
                        {
                            context.Trace(parameters.randomseed + "#" + number.ToString() + "." + i.ToString() + "  created (" + i + ")");
                        }
                        //await Task.Delay(100);
                    }
                    context.Trace("views created!!");
                }


               // await Task.Delay(180000);
                Task task;

                // Timer that gets results from the mini-robots and starts new mini-robots
                var timer = new System.Threading.Timer((object ot) =>
                {
                    Timer t = (Timer)ot;

                    // Get the intermediate results from the mini-robots
                    lock (reqstarted)
                    {
                        ticks++;

                        // get results
                        var c = minirobots.Count;

                        var started = new int[c];
                        var finished = new int[c];
                        var failed = new int[c];

                        for (var i = 0; i < c; i++)
                        {
                            started[i] = minirobots[i].reqstarted;
                            finished[i] = minirobots[i].reqfinished;
                            failed[i] = minirobots[i].reqfailed;
                        }

                        reqstarted.Add(started);
                        reqfinished.Add(finished);
                        reqfailed.Add(failed);
                        numclients.Add(robotscreated);
                    }


                    // start new mini-robots if necessary
                    if (ticks > parameters.clientticks)
                    {

                        // End of scenario
                        if (robotscreated > parameters.maxclients)
                        {
                            context.Trace("Finished");
                            t.Dispose();

                            // aggregate results for each round
                            tcs.SetResult(JsonConvert.SerializeObject(new ThroughputResult
                            {
                                numclients = numclients.ToArray(),
                                finished = reqfinished.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                                failed = reqfailed.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                                started = reqstarted.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray()
                            }));

                            // shutdown the views and minirobots
                            foreach (var cc in views)
                            {
                                task = cc.Deactivate();
                            }
                            foreach (var mm in minirobots)
                            {
                                mm.Stop();
                            }
                            return;
                        }

                        // add and start the new mini-robots
                        if (parameters.trace)
                        {
                            context.Trace("Adding new " + parameters.stepclients + " clients (" + robotscreated + ")");
                        }
                        ticks = 0;
                        for (var i = 0; i < parameters.stepclients; i++)
                        {
                            robotscreated++;
                            try
                            {
                                var viewid = random.Next(parameters.views);

                                var view = GrainClient.GrainFactory.GetGrain<IClient>(parameters.randomseed + "#" + number.ToString() + "." + viewid.ToString(), "Comp.Benchmarks." + parameters.client + "Client");
                                var deps = viewdependencies[viewid];
                                // Add a mini-robot, that will generate read/updates
                                var robot = new AltMiniRobot(i, view, deps, parameters, 1500, context);
                                minirobots.Add(robot);

                                var tt = Task.Factory.StartNew(() =>
                                {
                                    task = robot.Start();
                                });
                            }
                            catch (Exception e)
                            {
                                if (parameters.trace)
                                {
                                    context.Trace("Error while creating new client: " + e.ToString());
                                }
                            }
                        }
                    }

                });
                timer.Change(0, parameters.stepduration);


                return await tcs.Task;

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
