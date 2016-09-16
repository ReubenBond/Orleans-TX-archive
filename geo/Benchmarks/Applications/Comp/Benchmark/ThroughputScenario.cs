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
            get { return parameters.robots; }
        }

        public int Delay
        {
            get { return parameters.delay; }
        }


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            context.Trace("Initialization Started (" + parameters.views + " views from " + parameters.robots + " robots)...");

            var robottasks = new Task<string>[parameters.robots];
            for (int i = 0; i < robottasks.Length; i++)
                robottasks[i] = context.RunRobot(i, "init");

            await Task.WhenAll(robottasks);

            for (int i = 0; i < robottasks.Length; i++)
                if (robottasks[i].Result != "ok")
                {
                    context.Trace("robot " + i + " erroneous result: " + robottasks[i].Result);
                    throw new Exception("initialization failed");
                }

            context.Trace("Initialization Done.");
            context.Trace("Starting load ramp up...");

            for (int i = 0; i < robottasks.Length; i++)
                robottasks[i] = context.RunRobot(i, "load");

            await Task.WhenAll(robottasks);


            context.Trace("All Robots Done.");

            // to make compiler happy
            int[] finishedall = new int[0];
            int[] startedall = new int[0];
            int[] failedall = new int[0];
            int[] clientall = new int[0];

            for (int i = 0; i < robottasks.Length; i++)
            {
                var json = robottasks[i].Result;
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

            // wait before starting the next scenario
            await Task.Delay(parameters.delay);

            // we iterate to find a skip within up to twice the specified skip
            //int curskip = parameters.skip;

            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "mutation", context, mutationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);
            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "propagation", context, propagationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);

            return results.ToString();
        }
        public Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            var random = new Random(number ^ parameters.randomseed);

            if (args == "init")
                return InitializeViews(context, number);
            else
                return RunRobot(context, number);
        }

        private void CreateLocalViewAndItemReferences(int number, List<IClient> views, List<IItemGrain[]> viewdeps)
        {
            var random = new Random(number ^ parameters.randomseed);
            for (var i = 0; i < parameters.views; i++)
                if (i % parameters.robots == number)
                {
                    var deps = GetDependencies(parameters, random).ToArray();
                    var item = deps[random.Next(deps.Length)];
                    var key = parameters.randomseed + "#" + i.ToString();
                    var client = GrainClient.GrainFactory.GetGrain<IClient>(key, "Comp.Benchmarks." + parameters.client + "Client");
                    views.Add(client);
                    viewdeps.Add(deps);
                }
        }

        private async Task<string> InitializeViews(IRobotContext context, int number)
        {
            var views = new List<IClient>();
            var viewdeps = new List<IItemGrain[]>();
            CreateLocalViewAndItemReferences(number, views, viewdeps);
         
            var creationtasks = new List<Task>();

            context.Trace("creating " + parameters.views + " views and their items");

            for (int i = 0; i < views.Count(); i++)
            {
                creationtasks.Add(views[i].Initialize(
                   number,
                   parameters,
                   null,
                   parameters,
                   viewdeps[i]));

                if (parameters.trace)
                    context.Trace(views[i].ToString() + " created (" + i + ")");
            }

            // this may take a sizeable time because many grains are being activated
            await Task.WhenAll(creationtasks);

            return "ok";
        }
    


        public async Task<string> RunRobot(IRobotContext context, int number)
        {
            var views = new List<IClient>();
            var viewdeps = new List<IItemGrain[]>();
            CreateLocalViewAndItemReferences(number, views, viewdeps);

            var minirobots = new List<MiniRobot>(parameters.maxclients);
            var robotscreated = 0;
            var ticks = 0;
            var endticks = 0;
            var reqstarted = new List<int[]>();
            var reqfinished = new List<int[]>();
            var reqfailed = new List<int[]>();
            var numclients = new List<int>();
            var cts = new CancellationTokenSource();
            var tcs = new TaskCompletionSource<string>();
           
            // Timer that gets results from the mini-robots and starts new mini-robots
            using (var timer = new System.Threading.Timer((object ot) =>
            {
                if (tcs.Task.IsCompleted)
                    return;   // just in case we get an extra invocation after having finished already

                try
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
                            if (endticks++ > 100)
                            {
                                context.Trace("Finished");

                                // aggregate results for each round
                                tcs.SetResult(JsonConvert.SerializeObject(new ThroughputResult
                                {
                                    numclients = numclients.ToArray(),
                                    finished = reqfinished.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                                    failed = reqfailed.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                                    started = reqstarted.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray()
                                }));

                                return;
                            }
                            else
                            {
                                return;
                            }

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
                                var viewid = robotscreated % views.Count;
                                var view = views[viewid];
                                var deps = viewdeps[viewid];

                                // Add a mini-robot, that will generate read/updates
                                var robot = new MiniRobot(i, view, deps, parameters, 1500, context, cts.Token);
                                minirobots.Add(robot);

                                var tt = Task.Factory.StartNew(() => robot.Start());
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
                }
                catch (Exception e)
                {
                    context.Trace("Caught exception in robot timer: " + e.ToString());
                    tcs.TrySetException(e);
                }
            }))
            {
                timer.Change(0, parameters.stepduration);

                var result = await tcs.Task;

                // initiate shutdown of the views and the minirobots
                var shutdowntasks = new List<Task>();
                foreach (var cc in views)
                    shutdowntasks.Add(cc.ShutDown());
                cts.Cancel();

                // wait for all robots and clients to be shut down
                await Task.WhenAll(minirobots.Select(mr => mr.Task));
                await Task.WhenAll(shutdowntasks);

                return result;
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
