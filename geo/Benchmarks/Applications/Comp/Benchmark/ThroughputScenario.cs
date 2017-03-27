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
using Orleans.Runtime;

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
             {
                context.Trace("Initialization Started (" + parameters.views + " views from " + parameters.robots + " robots)...");
        
                var robottasks = new Task<string>[parameters.robots];

                for (int i = 0; i < robottasks.Length; i++)
                    robottasks[i] = context.RunRobot(i, "init");

                await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(15), "init views");

                for (int i = 0; i < robottasks.Length; i++)
                    if (robottasks[i].Result != "ok")
                    {
                        context.Trace("robot " + i + " erroneous result: " + robottasks[i].Result);
                        throw new Exception("initialization failed");
                    }

                context.Trace("Initialization Done.");
            }

            await Task.Delay(parameters.delay / 3);

            JObject results = null;
            {
                context.Trace($"Starting load ramp up (estimate: {parameters.EstimatedDuration()})...");

                var robottasks = new Task<string>[parameters.robots];

                for (int i = 0; i < robottasks.Length; i++)
                    robottasks[i] = context.RunRobot(i, "run");

                await Task.WhenAll(robottasks);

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
                var windows = new long[vectorlength - parameters.throughputwindow];
                var clients = new long[vectorlength - parameters.throughputwindow];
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
                results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);
                results["throughput"] = JToken.FromObject(windows);
                results["started"] = JToken.FromObject(startedall);
                results["clients"] = JToken.FromObject(clients);
                results["failed"] = JToken.FromObject(failedall);

                context.Trace("Ramp up done.");
            }

            await Task.Delay(parameters.delay / 2);

            {
                context.Trace("Unloading items...");

                var robottasks = new Task<string>[parameters.robots];

                for (int j = 0; j < robottasks.Length; j++)
                {
                    robottasks[j] = context.RunRobot(j, "unload");
                }

                await Task.WhenAll(robottasks).WithTimeout(TimeSpan.FromMinutes(15), "shutdown views");

                for (int j = 0; j < robottasks.Length; j++)
                    if (robottasks[j].Result != "ok")
                    {
                        context.Trace("robot " + j + " erroneous result: " + robottasks[j].Result);
                        throw new Exception("Unloading failed");
                    }

                context.Trace("Unloading Done.");
            }

            // wait before starting the next scenario
            await Task.Delay(parameters.delay / 3);
        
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

        private List<Tuple<int, IClient,IItemGrain[]>> CreateLocalViewAndItemReferences(int number)
        {
            var views = new List<Tuple<int, IClient, IItemGrain[]>>();
            var random = new Random(number ^ parameters.randomseed);
            for (var i = 0; i < parameters.views; i++)
                if (i % parameters.robots == number)
                {
                    var deps = GetDependencies(parameters, random).ToArray();
                    var item = deps[random.Next(deps.Length)];
                    var key = parameters.randomseed + "#" + i.ToString();
                    var client = GrainClient.GrainFactory.GetGrain<IClient>(key, "Comp.Benchmarks." + parameters.clientname + "Client");
                    views.Add(new Tuple<int, IClient, IItemGrain[]>(i, client, deps));
                }
            return views;
        }

        private Task<string> InitializeViewsAndItems(IRobotContext context, int number)
        {
            var views =  CreateLocalViewAndItemReferences(number);
         
            //var creationtasks = new List<Task>();
            var asyncpipeline = new AsyncPipeline(10);

            foreach (var tuple in views)
            {
                context.Trace("creating view " + tuple.Item2);

                
                asyncpipeline.Add(tuple.Item2.Initialize(
                   tuple.Item1,
                   parameters,
                   tuple.Item3));

                // create the view grains
                //creationtasks.Add(tuple.Item2.Initialize(
                //   tuple.Item1,
                 //  parameters,
                 //  tuple.Item3));
            }

            asyncpipeline.Wait();

            // this may take a sizeable time because many grains are being activated
            //await Task.WhenAll(creationtasks).WithTimeout(TimeSpan.FromMinutes(3), "initialize views");

            //foreach (var t in creationtasks) 
            //    if (!t.IsCompleted || t.IsFaulted)
            //        return "creation task failed: " + t.Exception;

            return Task.FromResult("ok");
        }

        private Task<string> UnloadViewsAndItems(IRobotContext context, int number)
        {
            var views = CreateLocalViewAndItemReferences(number);

            //var shutdowntasks = new List<Task>();
            var asyncpipeline = new AsyncPipeline(10);

            foreach (var tuple in views)
            {
                context.Trace("deactivating view " + tuple.Item2);


                asyncpipeline.Add(tuple.Item2.Deactivate());

                // create the view grains
                //shutdowntasks.Add(tuple.Item2.Deactivate());
            }
            asyncpipeline.Wait();

            //await Task.WhenAll(shutdowntasks).WithTimeout(TimeSpan.FromMinutes(3), "deactivate views");

            //foreach (var t in shutdowntasks)
           //     if (!t.IsCompleted || t.IsFaulted)
           //         return "shutdown task failed: " + t.Exception;

            return Task.FromResult("ok");
        }

        public async Task<string> RunRampUp(IRobotContext context, int number)
        {
            var views =  CreateLocalViewAndItemReferences(number);

            var minirobots = new List<MiniRobot>(parameters.maxclients);
            var robotscreated = 0;
            var ticks = 0;
            var endticks = 0;
            var reqstarted = new List<long[]>();
            var reqfinished = new List<long[]>();
            var reqfailed = new List<long[]>();
            var numclients = new List<long>();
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

                            var started = new long[c];
                            var finished = new long[c];
                            var failed = new long[c];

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
                                if (endticks++ > parameters.endticks)
                                    tcs.TrySetResult(true);

                                return;
                            }

                            var nr = Interlocked.Add(ref robotscreated, parameters.stepclients) - parameters.stepclients;

                            // add and start the new mini-robots
                            context.Trace($"Adding new {parameters.stepclients} clients ({nr}..{nr+parameters.stepclients-1}");

                            ticks = 0;
                            for (var i = 0; i < parameters.stepclients; i++)
                            {

                                try
                                {
                                    var viewid = nr % views.Count;
                                    var viewtuple = views[viewid];
                                    var view = viewtuple.Item2;
                                    var deps = viewtuple.Item3;

                                    // Start a mini-robot that generates reads/updates
                                    var dotracing = parameters.trace.Contains("M");
                                    var robot = new MiniRobot(number, nr, view, deps, parameters, 1500, dotracing ? context : null, cts.Token);
                                    minirobots.Add(robot);

                                    nr++;
                                }
                                catch (Exception e)
                                {
                                    context.Trace("Error while creating new client: " + e.ToString());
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

                await tcs.Task.WithTimeout(parameters.EstimatedDuration() + TimeSpan.FromMinutes(7), "run ticks");
          
                // initiate shutdown of the minirobots
                cts.Cancel();

                // wait for all minirobots to be shut down
                await Task.WhenAll(minirobots.Select(mr => mr.Task)).WithTimeout(TimeSpan.FromMinutes(1), "stop minirobots");
                
                // return aggregate results for each round
                return JsonConvert.SerializeObject(new ThroughputResult
                {
                    numclients = numclients.ToArray(),
                    finished = reqfinished.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    failed = reqfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    started = reqstarted.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray()
                });
            }
        }
    


        public static List<IItemGrain> GetDependencies(BaseParameters parameters, Random random)
        {
            var deps = new List<IItemGrain>();
            for (int i = 0; i < parameters.deps; i++)
            {
                var depkey = random.Next(parameters.items);
                deps.Add(GrainClient.GrainFactory.GetGrain<IItemGrain>((parameters.randomseed + depkey).ToString()));
            }
            return deps;
        }


    }
}
