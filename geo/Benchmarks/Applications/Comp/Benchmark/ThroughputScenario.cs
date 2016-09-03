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

        public class ClientResult
        {
            public List<float> mutationlatencies;
            public List<float> propagationlatencies;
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
                    for (int j = 0; j < response.finished.Count; j++)
                    {
                        finishedall[j] += finished[j];
                        startedall[j] += started[j];
                        clientall[j] += response.numclients[j];
                    }   
                }

               
                

               


                
            }


           

            var prev = 0;

            // calculate the sliding windows
            var windows = new int[finishedall.Length];
            for (int j = parameters.throughputwindow; j < finishedall.Length; j++)
            {
                windows[j] = finishedall[j] - startedall[prev];
                prev++;
            }

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);
            results["throughput"] = windows;

            // we iterate to find a skip within up to twice the specified skip
            //int curskip = parameters.skip;

            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "mutation", context, mutationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);
            //Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "propagation", context, propagationlatencies, parameters.clients, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);

            return results.ToString();
        }


        public async Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            try
            {
                var random = new Random(parameters.randomseed ^ parameters.randomseedoffset);
                var clients = new List<IClient>(parameters.maxclients);
                var runningclients = 0;
                var ticks = 0;
                var timer = new System.Timers.Timer(parameters.stepduration.TotalMilliseconds);

                var reqstarted = new List<int[]>();
                var reqfinished = new List<int[]>();
                var numclients = new List<int>();

                timer.Elapsed += async (sender, e) =>
                {
                    ticks++;

                    // get results
                    var c = clients.Count;
                    var finished = new int[c];
                    var started = new int[c];
                    for (var i=0; i<clients.Count; i++)
                    {
                        finished[i] = clients[i].GetReqFinished();
                        started[i] = clients[i].GetReqStarted();
                    }

                    reqstarted.Add(started);
                    reqfinished.Add(finished);
                    numclients.Add(c);

                    // start new clients if necessary
                    if (ticks > 100)
                    {
                        if (runningclients >= parameters.maxclients)
                        {
                            timer.Dispose();
                            return;
                        }

                        ticks = 0;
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
                        runningclients++;
                    }
                };

                return JsonConvert.SerializeObject(new ThroughputResult { numclients = numclients, finished = reqfinished, started = reqstarted });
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
