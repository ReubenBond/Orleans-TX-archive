using GeoBenchmarks.Common.Runtime;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orleans;
using Orleans.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common.Templates
{
   

    public abstract class FixedRateTemplate : IScenario
    {

        #region parameters

        // list of latency metrics to collect
        public abstract IEnumerable<string> LatencyMetrics { get; }

        // how many robots to run
        public abstract int NumRobots { get; }

        // maximum requests per second per robot
        public virtual double Rate { get { return 4; } }

        // test duration in seconds
        public virtual TimeSpan Duration { get { return TimeSpan.FromSeconds(20); } }

        // warmup time
        public virtual TimeSpan Warmup { get { return TimeSpan.FromSeconds(2); } }

        // cooldown time
        public virtual TimeSpan Cooldown { get { return TimeSpan.FromSeconds(2); } }

        // timeout for robot setup
        public virtual TimeSpan SetupTimeout { get { return TimeSpan.FromMinutes(15); } }

        // timeout for experiment
        public virtual TimeSpan RunTimeout { get { return Duration + TimeSpan.FromMinutes(15); } }

        // timeout for individual request
        public virtual TimeSpan RequestTimeout { get { return TimeSpan.FromMinutes(1); } }

        // timeout for cleanup
        public virtual TimeSpan CleanupTimeout { get { return TimeSpan.FromMinutes(15); } }


        public virtual bool DeactivateAtEnd {  get { return false; } }

        #endregion

        #region template specialization by subclass

        public abstract Task<IRobot> CreateRobot(IRobotContext context);

        public interface IRobotContext : ITracingRobotContext
        {
            void RecordLatency(string metric, float latency);
        }

        public interface IRobot
        {
            Task IssueRequest();

            Task<string> Cleanup();
        }

        protected virtual void ValidateCleanup(JObject result, IConductorContext context, Task<string>[] results)
        {
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i].Result != "ok")
                {
                    var error = "robot " + i + " erroneous result: " + results[i].Result;
                    result["error"] = error;
                    context.Trace(error);
                }
            }
        }

        protected virtual Task Prologue(IConductorContext context)
        {
            return Task.CompletedTask;
        }

        #endregion

        #region results

        public static void GeneratePowerQueryForResults(PowerQueryBuilder pq)
        {
            // expand columns
            pq.ExpandColumn("Content", nameof(TestSummary.coordinates), nameof(TestSummary.parameters), nameof(TestSummary.results));
            pq.ExpandColumn("coordinates", nameof(TestCoordinates.scenarioname));
            pq.ExpandColumn("results", LatencyStatistics.Stats.ToArray());

            pq.Transform("sort", "Table.Sort", $"{{{{\"{nameof(TestCoordinates.scenarioname)}\", Order.Ascending}}}}");

            pq.ExpandVectors(LatencyStatistics.Stats.ToArray()); 

            pq.SetToNumberType("Set Types", LatencyStatistics.Stats.Skip(1).ToArray());

            pq.Transform("Add Column - Space", "Table.AddColumn", "\"Space\", each [min]");
            pq.Transform("Add Column - LeftWhisker", "Table.AddColumn", "\"LeftWhisker\", each [q1]-[min]");
            pq.Transform("Add Column - LeftBox", "Table.AddColumn", "\"LeftBox\", each [median]-[q1]");
            pq.Transform("Add Column - RightBox", "Table.AddColumn", "\"RightBox\", each [q3]-[median]");
            pq.Transform("Add Column - RightWhisker", "Table.AddColumn", "\"RightWhisker\", each [max]-[q3]");

            pq.SetToNumberType("Fix Box and Whisker Types", "Space", "LeftWhisker", "LeftBox", "RightBox", "RightWhisker");
        }

        #endregion


        #region implementation

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            JObject results = new JObject();
            try
            {
                await Prologue(context);
                {
                    context.Trace($"Setup {NumRobots} Robots at {DateTime.UtcNow}...");
                    var stopwatch = new Stopwatch();
                    stopwatch.Start();
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "setup");
                    await Task.WhenAll(tasks).WithTimeout(SetupTimeout + TimeSpan.FromSeconds(10), "setup robots").WithCancellation(token);
                    for (int i = 0; i < tasks.Length; i++)
                        if (tasks[i].Result != "ok")
                        {
                            context.Trace("robot " + i + " erroneous result: " + tasks[i].Result);
                            throw new Exception("initialization failed");
                        }
                    context.Trace($"Setup Completed after {stopwatch.Elapsed}.");
                }
                if (this is IOrleansLogLevels)
                {
                    context.Trace($"Setting Log Levels...");
                    var answer = await context.RunRobot(0, "setloglevels");
                    if (answer != "ok")
                    {
                        context.Trace("error: " + answer);
                        throw new Exception("Setting log levels failed");
                    }
                    context.Trace($"Done.");
                }
                RuntimeCounters counters1;
                {
                    context.Trace($"Reading Runtime Counters...");
                    var json = await context.RunRobot(0, "readcounters");
                    counters1 = JsonConvert.DeserializeObject<RuntimeCounters>(json);
                    context.Trace($"ActivationCount={counters1.ActivationCount}");
                }
                {
                    context.Trace($"Run {NumRobots} Robots at {DateTime.UtcNow}...");
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "run");
                    await Task.WhenAll(tasks).WithTimeout(RunTimeout + TimeSpan.FromSeconds(10), "run robots").WithCancellation(token);
                    context.Trace("Experiment Completed.");
                    CollectResults(results, context, tasks);
                }
                RuntimeCounters counters2;
                {
                    context.Trace($"Reading Runtime Counters...");
                    var json = await context.RunRobot(0, "readcounters");
                    counters2 = JsonConvert.DeserializeObject<RuntimeCounters>(json);
                    long messages = counters2.SentMessages - counters1.SentMessages;
                    long activationCountDelta = counters2.ActivationCount - counters1.ActivationCount;
                    context.Trace($"Messages={messages} ActivationCountDelta={activationCountDelta}");
                }
                {
                    context.Trace($"Cleanup {NumRobots} Robots at {DateTime.UtcNow}...");
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "cleanup");
                    await Task.WhenAll(tasks).WithTimeout(CleanupTimeout + TimeSpan.FromSeconds(10), "cleanup robots").WithCancellation(token);
                    ValidateCleanup(results, context, tasks);
                    context.Trace("Cleanup Completed.");
                }
                if (DeactivateAtEnd)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2));
                    context.Trace($"Deactivating Grains...");
                    var answer = await context.RunRobot(0, "deactivate");
                    if (answer != "ok")
                    {
                        var error = "Deactivating Grains failed: " + answer;
                        results["error"] = error;
                        context.Trace(error);
                    }
                    else
                    {
                        context.Trace($"Deactivation complete.");
                    }
                }
                return results.ToString();
            }
            finally
            {
                if (context.Coordinates.islastscenario)
                {
                    context.Trace($"Copying logs at {DateTime.UtcNow}...");
                    var answer = await context.RunRobot(0, "copylogs");
                    if (answer != "ok")
                    {
                        var error = "Copying logs failed: " + answer;
                        results["error"] = error;
                        context.Trace(error);
                    }
                    else
                    {
                        context.Trace("Log-Copy complete.");
                    }
                }
            }
        }

 
        private int rounds { get { return (int)(Duration.TotalSeconds * Rate); } }

        private int skip { get { return (int)(Warmup.TotalSeconds * Rate); } }

        private int chop { get { return (int)(Cooldown.TotalSeconds * Rate); } }


        private void CollectResults(JObject results, IConductorContext context, Task<string>[] tasks)
        {
            // organize latency results into arrays by rounds
            var latencies = new Dictionary<string, double[,]>();
            foreach (var m in LatencyMetrics)
            {
                latencies.Add(m, new double[rounds, NumRobots]);
            }

            for (int i = 0; i < tasks.Length; i++)
            {
                var json = tasks[i].Result;
                Dictionary<string, float[]> response;
                try
                {
                    response = JsonConvert.DeserializeObject<Dictionary<string, float[]>>(json);
                }
                catch (Exception)
                {
                    var msg = $"robot R{i:D6} failed with {json}";
                    context.Trace(msg);
                    results["error"] = msg;
                    return;
                }

                foreach (var m in LatencyMetrics)
                {
                    float[] measurements = response[m];
                    for (int j = 0; j < measurements.Length; j++)
                    {
                        latencies[m][j, i] = measurements[j];
                    }
                }
            }

            // add statistics for each latency metric into the results

            LatencyStatistics.SummarizeStatistics(results, context, latencies, NumRobots, rounds, skip, skip, chop);
        }

        private class RobotContextWrapper : IRobotContext
        {

            public Common.IRobotContext context;
            public Action<string, float> recorder;

            public int RobotNumber => context.RobotNumber;
            public string Id => context.Id;

            public IRobot Robot;


            public void Trace(string msg)
            {
                context.Trace(msg);
            }

            public void RecordLatency(string metric, float latency)
            {
                recorder(metric, latency);
            }
        }

        public async Task<string> RobotScript(Common.IRobotContext context, int robotnumber, string args)
        {
            if (args == "setup")
            {
                if (robotnumber == 0 && (this is IOrleansLogLevels))
                {
                    var mgmt = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);
                    await mgmt.SendControlCommandToProvider(typeof(SiloAgent).FullName, SiloAgent.ProviderName, (int)SiloAgent.Commands.StartInit, context.Coordinates);
                }
                var wrapper = new RobotContextWrapper()
                {
                    context = context,
                    recorder = (m,l) => throw new InvalidOperationException("cannot record latency during setup")
                };
                wrapper.Robot = await CreateRobot(wrapper).WithTimeout(SetupTimeout, $"create robot R{robotnumber:D6}");
                context.State = wrapper;
                return "ok";
            }
            else if (args == "run")
            {
                return await Run(context, robotnumber).WithTimeout(RunTimeout, $"run robot R{robotnumber:D6}");
            }

            else if (args == "cleanup")
            {
                var wrapper = (RobotContextWrapper)context.State;
                wrapper.recorder = (m, l) => throw new InvalidOperationException("cannot record latency during cleanup");
                return await wrapper.Robot.Cleanup().WithTimeout(CleanupTimeout, $"cleanup robot R{robotnumber:D6}");
            }

            else if (args == "copylogs")
            {
                var mgmt = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);
                await mgmt.SendControlCommandToProvider(typeof(SiloAgent).FullName, SiloAgent.ProviderName, (int)SiloAgent.Commands.CopyLog, context.Coordinates);
                return "ok";
            }

            else if (args == "setloglevels")
            {
                var mgmt = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);
                await mgmt.SendControlCommandToProvider(typeof(SiloAgent).FullName, SiloAgent.ProviderName, (int)SiloAgent.Commands.EndInit, context.Coordinates);

                await LogLevels.SetLogLevels((IOrleansLogLevels)this, context.Trace);
                return "ok";
            }

            else if (args == "readcounters")
            {
                var counters = await RuntimeCounters.ReadRuntimeCounters(context.Trace);
                return JsonConvert.SerializeObject(counters, SerializerSettings);
            }

            else if (args == "deactivate")
            {
                var mgtgrain = GrainClient.GrainFactory.GetGrain<Orleans.Runtime.IManagementGrain>(0);
                var hosts = (await mgtgrain.GetHosts(true)).Keys.ToArray();
                await mgtgrain.ForceActivationCollection(TimeSpan.FromSeconds(2));
                return "ok";
            }

            else
            {
                return "invalid arg";
            }
        }

     


        public async Task<string> Run(Common.IRobotContext context, int robotnumber)
        {
            var period = 1000 / Rate;

            // delay each robot differently so they run staggered
            await Task.Delay(TimeSpan.FromMilliseconds(period * robotnumber / NumRobots));

            var ratetimer = new Stopwatch();
            var requesttimer = new Stopwatch();
            var result = new Dictionary<string, List<float>>();

            foreach (var m in LatencyMetrics)
                result.Add(m, new List<float>());
            
            ratetimer.Start();
            var numrequests = 0;

            while (numrequests < rounds)
            {
                try
                {
                    var measured = new Dictionary<string, float>();
                    var wrapper = (RobotContextWrapper)context.State;
                    wrapper.recorder = (m, l) =>
                        {
                            if (measured.ContainsKey(m))
                                throw new Exception("must not record same latency metric twice");
                            measured[m] = l;
                        };                   

                    await wrapper.Robot.IssueRequest().WithTimeout(RequestTimeout, $"robot R{robotnumber:D6} request {numrequests}");

                    // append measured latency / latencies
                    foreach(var m in LatencyMetrics)
                    {
                        result[m].Add(measured.ContainsKey(m) ? measured[m] : 0);
                    }
                }
                catch (Exception e)
                {
                    context.Trace("Exception in request: " + e);
                    throw e;
                }

                numrequests++;

                if (numrequests < rounds)
                {
                    // rate control: do not issue more than 1 request per period
                    var aheadofrate = (int)(numrequests * period - ratetimer.ElapsedMilliseconds);
                    if (aheadofrate > 0)
                    {
                        await Task.Delay(aheadofrate).ConfigureAwait(false);
                    }         
                }
            }

           
            return JsonConvert.SerializeObject(result, SerializerSettings);
        }

        protected static JsonSerializerSettings SerializerSettings = new JsonSerializerSettings()
        {
            TypeNameHandling = TypeNameHandling.None
        };

        #endregion
    }
    
}
