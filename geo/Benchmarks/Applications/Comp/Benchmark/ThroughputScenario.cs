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

     


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            context.Trace("Initialization Started (" + parameters.views + " views from " + parameters.robots + " robots)...");

            var robottasks = new Task<string>[parameters.robots];
            for (int i = 0; i < robottasks.Length; i++)
                robottasks[i] = context.RunRobot(i, "init");

            await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(3), "init views and items");

            for (int i = 0; i < robottasks.Length; i++)
                if (robottasks[i].Result != "ok")
                {
                    context.Trace("robot " + i + " erroneous result: " + robottasks[i].Result);
                    throw new Exception("initialization failed");
                }

            context.Trace("Initialization Done.");

            await Task.Delay(parameters.delay / 4);

            context.Trace("Starting load ramp up...");

            for (int i = 0; i < robottasks.Length; i++)
                robottasks[i] = context.RunRobot(i, "run");

            await Task.WhenAll(robottasks);


            context.Trace("All Robots Done.");


            var jresults = new ThroughputResult[robottasks.Length];
            var vectorlength = int.MaxValue;
            for (int i = 0; i < robottasks.Length; i++)
            {
                var json = robottasks[i].Result;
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
                catch (Exception e)
                {
                    context.Trace("robot failed with " + json);
                    return "error";
                }
            }

            int[] finishedall = new int[vectorlength];
            int[] startedall = new int[vectorlength];
            int[] failedall = new int[vectorlength];
            int[] clientall = new int[vectorlength];

            for (int i = 0; i < robottasks.Length; i++)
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
        

            // calculate the sliding windows
            var start = 0;
            var windows = new int[vectorlength - parameters.throughputwindow];
            var clients = new int[vectorlength - parameters.throughputwindow];
            for (int end = parameters.throughputwindow; end < vectorlength; end++)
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

            context.Trace("Unloading items...");

            for (int j = 0; j < robottasks.Length; j++)
                robottasks[j] = context.RunRobot(j, "unload");

            await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(3), "shutdown views and items");

            for (int j = 0; j < robottasks.Length; j++)
                if (robottasks[j].Result != "ok")
                {
                    context.Trace("robot " + j + " erroneous result: " + robottasks[j].Result);
                    throw new Exception("Unloading failed");
                }

            context.Trace("Unloading Done.");

            // wait before starting the next scenario
            await Task.Delay(parameters.delay / 2);

            context.Trace("Delay Done.");

        
            return results.ToString();
        }
        public Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            var random = new Random(number ^ parameters.randomseed);

            if (args == "init")
                return InitializeViewsAndItems(context, number);
            else if (args == "run")
                return RunRampUp(context, number);
            else if (args == "unload")
                return UnloadViewsAndItems(context, number);
            else
                return Task.FromResult("invalid arg");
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

        private async Task<string> InitializeViewsAndItems(IRobotContext context, int number)
        {
            var views = new List<IClient>();
            var viewdeps = new List<IItemGrain[]>();
            CreateLocalViewAndItemReferences(number, views, viewdeps);
         
            var creationtasks = new List<Task>();

            context.Trace("creating " + parameters.views + " views and their items");

            for (int i = 0; i < views.Count(); i++)
            {
                // create the view grains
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
    


        public async Task<string> RunRampUp(IRobotContext context, int number)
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
            var tcs = new TaskCompletionSource<bool>();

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
                                    tcs.TrySetResult(true);

                                return;
                            }

                            var nr = Interlocked.Add(ref robotscreated, parameters.stepclients) - parameters.stepclients;

                            // add and start the new mini-robots
                            if (parameters.trace)
                            {
                                context.Trace($"Adding new {parameters.stepclients} clients ({nr})");
                            }

                            ticks = 0;
                            for (var i = 0; i < parameters.stepclients; i++)
                            {
                                
                                try
                                {
                                    var viewid = nr % views.Count;
                                    var view = views[viewid];
                                    var deps = viewdeps[viewid];
                                    nr++;

                                    // Add a mini-robot, that will generate read/updates
                                    var robot = new MiniRobot(nr, view, deps, parameters, 1500, parameters.trace ? context : null, cts.Token);
                                    minirobots.Add(robot);

                                    Task.Factory.StartNew(() => robot.Start());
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
                }
            }))
            {
                timer.Change(0, parameters.stepduration);

                await tcs.Task;
          
                // initiate shutdown of the views and the minirobots
                var shutdowntasks = new List<Task>();
                foreach (var cc in views)
                    shutdowntasks.Add(cc.Deactivate());
                cts.Cancel();

                // wait for all robots and clients to be shut down
                await Task.WhenAll(minirobots.Select(mr => mr.Task));
                await Task.WhenAll(shutdowntasks);    
                
                // return aggregate results for each round
                return JsonConvert.SerializeObject(new ThroughputResult
                {
                    numclients = numclients.ToArray(),
                    finished = reqfinished.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                    failed = reqfailed.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray(),
                    started = reqstarted.Select((ns) => ns.Aggregate(0, (a, n) => a + n)).ToArray()
                });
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

        private async Task<string> UnloadViewsAndItems(IRobotContext context, int number)
        {
            var items = new HashSet<IItemGrain>();
            var tasks = new List<Task>();

            // gather a list of all used items
            for (int r = 0; r <= number; r++)
            {
                var views = new List<IClient>();
                var viewdeps = new List<IItemGrain[]>();
                CreateLocalViewAndItemReferences(r, views, viewdeps);
                foreach (var dl in viewdeps)
                    foreach (var d in dl)
                        if (items.Add(d))
                            if (r == number)
                                tasks.Add(d.Deactivate());
            }

            await Task.WhenAll(tasks);

            await Task.Delay(2000);

            return "ok";
        }

      

    }
}
