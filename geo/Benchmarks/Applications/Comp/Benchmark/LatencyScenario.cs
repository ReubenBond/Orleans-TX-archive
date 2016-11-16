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
using Orleans.Runtime;

namespace Comp.Benchmarks
{
    class LatencyScenario<Client> : IScenario, IScenarioWithTracing where Client : IClient, new()
    {
        public LatencyParameters parameters;

        public string JsonParameters
        {
            get { return JsonConvert.SerializeObject(parameters); }
        }

        public LatencyScenario(LatencyParameters parameters, int? seed = null)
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
 

        public IEnumerable<KeyValuePair<string, Severity>> GetLogLevels()
        {
            if (parameters.trace.Contains("3"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose3);
            }
            else if (parameters.trace.Contains("2"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose2);
            }
            else if (parameters.trace.Contains("1"))
            {
                yield return new KeyValuePair<string, Severity>("ReactiveCacheManager", Severity.Verbose);
            }
        }

        public class ClientResult
        {
            public List<float> mutationlatencies;
            public List<float> propagationlatencies;
        }


        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            context.Trace("Starting " + parameters.robots + " Clients...");




            var clienttasks = new Task<string>[parameters.robots];
            for (int i = 0; i < clienttasks.Length; i++)
                clienttasks[i] = context.RunRobot(i);

            await Task.WhenAll(clienttasks);

            context.Trace("Clients are Done.");

            // organize latency results into arrays by rounds
            var mutationlatencies = new double[parameters.rounds, parameters.robots];
            var propagationlatencies = new double[parameters.rounds, parameters.robots];

            for (int i = 0; i < clienttasks.Length; i++)
            {
                var json = clienttasks[i].Result;
                ClientResult response;
                try
                {
                    response = JsonConvert.DeserializeObject<ClientResult>(json);
                }
                catch (Exception e)
                {
                    //throw new Exception("Invalid response by client " + i + ": " + clienttasks[i].Result + "[" + e + "]");
                    context.Trace($"robot R{i:D6} failed with {json}");
                    break;
                }

                Util.Assert(response.mutationlatencies.Count == parameters.rounds, "wrong updatelatency vector size by client " + i);
                Util.Assert(response.propagationlatencies.Count == parameters.rounds, "wrong extralatency vector size by client " + i);

                for (int j = 0; j < parameters.rounds; j++)
                {
                    mutationlatencies[j, i] = response.mutationlatencies[j];
                    propagationlatencies[j, i] = response.propagationlatencies[j];
                }
            }

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);

            // we iterate to find a skip within up to twice the specified skip
            int curskip = parameters.skip;

            Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "mutation", context, mutationlatencies, parameters.robots, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);
            Statistics.SummarizeLatencyAndComputeSuggestedSkip(results, "propagation", context, propagationlatencies, parameters.robots, parameters.rounds, parameters.skip, parameters.skip, parameters.chop);

            return results.ToString();
        }


        public async Task<string> RobotScript(IRobotContext context, int number, string args)
        {
            var result = new ClientResult()
            {
                mutationlatencies = new List<float>(),
                propagationlatencies = new List<float>(),
            };

            var ratetimer = new Stopwatch();
            var requesttimer = new Stopwatch();
            var random = new Random(number ^ parameters.randomseed);

            var deps = GetDependencies(parameters, random).ToArray();

            IClient client;
            if (parameters.runClientsInSilo)
            {
                client = GrainClient.GrainFactory.GetGrain<IClient>((random.Next() + number).ToString(), "Comp.Benchmarks." + parameters.clientname + "Client");
            }
            else
            {
                client = new Client();
            }
            var initresult = await client.Initialize(
                   number,
                   parameters,
                   deps).WithTimeout(TimeSpan.FromSeconds(30), "init");


            context.Trace(string.Format("initialized result={0} deps={1}",
                string.Join(",", initresult.Select(p => string.Format("{0}:{1}", p.Key, p.Value))),
                string.Join(",", deps.Select(d => d.ToString()))));

            // wait before starting the delay
            await Task.Delay(TimeSpan.FromMilliseconds(parameters.delay / 4));

            // delay each robot by a random delay so they run staggered
            await Task.Delay(parameters.period + random.Next(parameters.period));

            ratetimer.Start();
            var numrequests = 0;

            while (numrequests < parameters.rounds)
            {
                try
                {
                    var randomitem = deps[random.Next(deps.Length)];

                    if (parameters.trace.Contains("M"))
                        context.Trace(string.Format("mutating {0}: on {1}", number, randomitem));


                    var pair = await client.Mutate(randomitem).WithTimeout(TimeSpan.FromSeconds(25), "mutate");
                    var mutation_time = pair.Key;
                    var propagation_time = pair.Value;

                    result.mutationlatencies.Add((float)mutation_time.TotalMilliseconds);
                    result.propagationlatencies.Add((float)propagation_time.TotalMilliseconds);

                }
                catch (Exception e)
                {
                    context.Trace("Exception in request: " + e);
                    throw e;
                }

                numrequests++;

                if (numrequests < parameters.rounds)
                {
                    // rate control: do not issue more than 1 request per period
                    var aheadofrate = (int)(numrequests * parameters.period - ratetimer.ElapsedMilliseconds);
                    if (aheadofrate > 0)
                    {
                        // randomize to avoid convoying
                        aheadofrate = aheadofrate - random.Next(Math.Min(aheadofrate - 1, 100));
                        await Task.Delay(aheadofrate).ConfigureAwait(false);
                    }
                    //else
                    //{
                    //    context.Trace("Robot could not keep up with the rounds");
                    //    throw new Exception("Robot could not keep up with the rounds");
                    //}
                }
            }

            await Task.Delay(TimeSpan.FromMilliseconds(parameters.delay / 4));

            await client.Deactivate().WithTimeout(TimeSpan.FromSeconds(25), "deactivate");

            await Task.Delay(TimeSpan.FromMilliseconds(parameters.delay / 2));

            return JsonConvert.SerializeObject(result);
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
