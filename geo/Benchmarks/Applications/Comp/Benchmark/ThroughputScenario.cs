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

            context.Trace("Starting " + parameters.robots + " Clients...");

            var clienttasks = new Task<string>[parameters.robots];
            for (int i = 0; i < clienttasks.Length; i++)
                clienttasks[i] = context.RunRobot(i);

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
            try
            {
                var random = new Random(number ^ parameters.randomseed);
                var clients = new List<IClient>(parameters.maxclients);
                var mutators = new List<MutationGenerator>(parameters.maxclients);
                var runningclients = 0;
                var ticks = 0;
                var reqstarted = new List<int[]>();
                var reqfinished = new List<int[]>();
                var reqfailed = new List<int[]>();
                var numclients = new List<int>();

                var tcs = new TaskCompletionSource<string>();

                // not threadsafe
                var timer = new System.Threading.Timer((object ot) =>
                {
                    Timer t = (Timer)ot;

                    // Get the intermediate results from the mutators
                    lock (reqstarted)
                    {
                        ticks++;

                        // get results
                        var c = mutators.Count;

                        var started = new int[c];
                        var finished = new int[c];
                        var failed = new int[c];

                        for (var i = 0; i < c; i++)
                        {
                            started[i] = mutators[i].reqfinished;
                            finished[i] = mutators[i].reqstarted;
                            failed[i] = mutators[i].reqfailed;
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
                        if (runningclients >= parameters.maxclients)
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

                            // shutdown the clients and mutators
                            foreach (var cc in clients)
                            {
                                var task = cc.ShutDown();
                            }
                            foreach (var mm in mutators)
                            {
                                mm.Stop();
                            }
                            return;
                        }

                        // add and start the new clients
                        if (parameters.trace)
                        {
                            context.Trace("Adding new " + parameters.stepclients + " clients (" + runningclients + ")");
                        }
                        ticks = 0;
                        for (var i = 0; i < parameters.stepclients; i++)
                        {
                            runningclients++;
                            Task.Factory.StartNew(async () =>
                            {
                                var depkey = random.Next(parameters.items);
                                var deps = GetDependencies(parameters, random).ToArray();
                                var item = deps[random.Next(deps.Length)];

                                // Add a client, that will determine the propagation protocol (silo)
                                var client = GrainClient.GrainFactory.GetGrain<IClient>(random.Next() + number, "Comp.Benchmarks." + parameters.client + "Client");
                                clients.Add(client);

                                var res = await client.Initialize(
                                   number,
                                   parameters,
                                   null,
                                   parameters,
                                   deps).ConfigureAwait(false);

                                // Add a generator, that will generate mutations (client)
                                var generator = new MutationGenerator(item, number, parameters.throughputwindow * parameters.stepduration, context);
                                mutators.Add(generator);

                                var task = generator.Start();
                            });
                        }
                    }

                });
                timer.Change(0, parameters.stepduration);

           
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
