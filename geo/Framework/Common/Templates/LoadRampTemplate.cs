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
 

    public abstract class LoadRampTemplate : IScenario
    {

        #region parameters

        // the configuration in which this scenario is running
        public abstract TestConfiguration Configuration { get; }

        // starting load (= # of request loops = # concurrent requests)
        public abstract int StartLoad { get; }

        // time to go from zero to max load
        public virtual TimeSpan RampDuration { get { return TimeSpan.FromSeconds(20); } }

        // maximum load (= # of request loops = # concurrent requests)
        public abstract int MaxLoad { get; }

        // time to stay at max load
        public virtual TimeSpan HoldDuration { get { return TimeSpan.FromSeconds(10); } }

        // load step between reported data
        public virtual int Resolution { get; }

        // granularity of collection steps
        public virtual TimeSpan SamplingPeriod { get { return TimeSpan.FromMilliseconds(500); } }

        // how many steps to include for smoothing throughput result
        public virtual TimeSpan ThroughputWindow { get { return TimeSpan.FromSeconds(3); } }

        // cooldown time
        public virtual TimeSpan Cooldown { get { return TimeSpan.FromSeconds(2); } }

        // timeout for robot setup
        public virtual TimeSpan SetupTimeout { get { return TimeSpan.FromMinutes(15); } }

        // timeout for experiment
        public virtual TimeSpan RunTimeout { get { return RampDuration + HoldDuration + Cooldown + TimeSpan.FromMinutes(15); } }

        // timeout for shutting down request loops
        public virtual TimeSpan RequestLoopShutdownTimeout { get { return TimeSpan.FromMinutes(1); } }

        // timeout for cleanup
        public virtual TimeSpan CleanupTimeout { get { return TimeSpan.FromMinutes(15); } }


        #endregion

        #region template specialization by subclass

        public abstract Task<IRobot> InitializeRobot(IRobotContext context);

        public interface IRobot
        {
            Task StartNewRequestLoop(IRequestLoopContext context);

            Task Cleanup();
        }
 
        public interface IRequestLoopContext : IThroughputRecorder, ITracingRobotContext
        {
            int RequestLoopNumber { get; }

            CancellationToken CancellationToken { get; }
        }

        public interface IThroughputRecorder
        {
            void RecordStarted();

            void RecordFinished();

            void RecordFinishedLatency(double latency);

            void RecordFailed();

            void RecordDeadlineFailed();

            void RecordExceptionFailed();

            void RecordPreconditionFailed();
        }
        
        #endregion

        #region results

        public static void GeneratePowerQueryForResults(PowerQueryBuilder pq)
        {
            var tpstats = new string[] { "time", "load", "started", "finished", "failed", "max_cpu", "min_cpu", "avg_cpu", "exceptions", "deadline_misses", "precondition_failures" };

            // expand columns
            pq.ExpandColumn("Content", nameof(TestSummary.coordinates), nameof(TestSummary.parameters), nameof(TestSummary.results));
            pq.ExpandColumn("coordinates", nameof(TestCoordinates.scenarioname));
            pq.ExpandColumn("results", tpstats);

            pq.ExpandVectors(tpstats);

            pq.SetToNumberType("Set Types", tpstats);

            pq.SortBy(nameof(TestCoordinates.scenarioname), "time");
        }

        #endregion


        #region implementation

        // one robot per front end
        public int NumRobots { get { return Configuration.frontends * Configuration.datacenters.Length; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            try
            {
                {
                    context.Trace($"Start Initialization of {NumRobots} Robots at {DateTime.UtcNow}...");
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "init");
                    await Task.WhenAll(tasks).WithTimeout(SetupTimeout + TimeSpan.FromSeconds(10), "initialization").WithCancellation(token);
                    for (int i = 0; i < tasks.Length; i++)
                        if (tasks[i].Result != "ok")
                        {
                            context.Trace("robot " + i + " erroneous result: " + tasks[i].Result);
                            throw new Exception("initialization failed");
                        }
                    context.Trace("Initialization Completed.");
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
                string result;
                {
                    context.Trace($"Starting load experiment (estimated duration: {RampDuration + HoldDuration + Cooldown})...");
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "run");
                    await Task.WhenAll(tasks).WithTimeout(RunTimeout + TimeSpan.FromSeconds(10), "run").WithCancellation(token);
                    context.Trace("Experiment Completed.");
                    result = CollectResults(context, tasks);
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
                    context.Trace($"Cleanup started at {DateTime.UtcNow}...");
                    var tasks = new Task<string>[NumRobots];
                    for (int i = 0; i < tasks.Length; i++)
                        tasks[i] = context.RunRobot(i, "cleanup");
                    await Task.WhenAll(tasks).WithTimeout(CleanupTimeout + TimeSpan.FromSeconds(10), "cleanup").WithCancellation(token);
                    for (int i = 0; i < tasks.Length; i++)
                        if (tasks[i].Result != "ok")
                        {
                            context.Trace("robot " + i + " erroneous result: " + tasks[i].Result);
                            throw new Exception("cleanup failed");
                        }
                    context.Trace("Cleanup Completed.");
                }
                {
                    //await Task.Delay(TimeSpan.FromSeconds(2));
                    //context.Trace($"Deactivating Grains...");
                    //var answer = await context.RunRobot(0, "deactivate");
                    //if (answer != "ok")
                    //{
                    //    context.Trace("error: " + answer);
                    //    throw new Exception("Deactivating Grains failed");
                    //}
                    //context.Trace($"Done.");
                }

                return result;
            }
            finally
            {
                if (context.Coordinates.islastscenario)
                {
                    context.Trace($"Copying logs at {DateTime.UtcNow}...");
                    var result = await context.RunRobot(0, "copylogs");
                    if (result != "ok")
                    {
                        context.Trace("error: " + result);
                        throw new Exception("Copying logs failed");
                    }
                    context.Trace("Copying logs completed.");
                }
            }
        }

        private class RobotResult
        {
            public long[] numclients { get; set; }
            public long[] started { get; set; }
            public long[] finished { get; set; }
            public long[] failed { get; set; }
            public long[] deadlinefailed { get; set; }
            public long[] exceptionfailed { get; set; }
            public long[] preconditionfailed { get; set; }
            public List<double>[] finishedlatencies { get; set; }

            public double[] maxcpu { get; set; }
            public double[] mincpu { get; set; }
            public double[] avgcpu { get; set; }
        }

        private string CollectResults(IConductorContext context, Task<string>[] robottasks)
        {
            var jresults = new RobotResult[robottasks.Length];
            var vectorlength = int.MaxValue;
            for (int i = 0; i < robottasks.Length; i++)
            {
                var json = robottasks[i].Result;
                try
                {
                    var r = JsonConvert.DeserializeObject<RobotResult>(json);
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
            long[] exceptionfailedall = new long[vectorlength];
            long[] deadlinefailedall = new long[vectorlength];
            long[] preconditionfailedall = new long[vectorlength];
            List<double>[] finishedlatencies = new List<double>[vectorlength];

            // initialize accumulator list.
            for (int i = 0; i < vectorlength; i++)
            {
                finishedlatencies[i] = new List<double>();
            }

            for (int i = 0; i < robottasks.Length; i++)
            {
                var response = jresults[i];
                for (int j = 0; j < vectorlength; j++)
                {
                    finishedall[j] += response.finished[j];
                    startedall[j] += response.started[j];
                    failedall[j] += response.failed[j];
                    clientall[j] += response.numclients[j];
                    exceptionfailedall[j] += response.exceptionfailed[j];
                    deadlinefailedall[j] += response.deadlinefailed[j];
                    preconditionfailedall[j] += response.preconditionfailed[j];
                    finishedlatencies[j].AddRange(response.finishedlatencies[j]);
                }
            }


            // calculate the sliding windows
            var throughputwindow = Math.Min(vectorlength - 1, (int)(ThroughputWindow.TotalMilliseconds / SamplingPeriod.TotalMilliseconds));
            var windowWidthInSeconds = throughputwindow * SamplingPeriod.TotalSeconds;
            var windowTime = new double[vectorlength - throughputwindow];
            var windowStarts = new double[vectorlength - throughputwindow];
            var windowSuccesses = new double[vectorlength - throughputwindow];
            var windowFailures = new double[vectorlength - throughputwindow];
            var windowClients = new int[vectorlength - throughputwindow];
            var windowDeadlineFailures = new double[vectorlength - throughputwindow];
            var windowExceptionFailures = new double[vectorlength - throughputwindow];
            var windowPreconditionFailures = new double[vectorlength - throughputwindow];
            var maxCpu = new double[vectorlength - throughputwindow];
            var minCpu = new double[vectorlength - throughputwindow];
            var avgCpu = new double[vectorlength - throughputwindow];
            var buckets = Math.Min(vectorlength - throughputwindow, 100);

            for (int end = throughputwindow; end < vectorlength; end++)
            {
                var start = end - throughputwindow;

                // time (take end of window)
                windowTime[start] = SamplingPeriod.TotalMilliseconds * end;

                // number of requests that started in the window
                windowStarts[start] = (startedall[end] - startedall[start]) / windowWidthInSeconds;

                // number of requests that succeeded in the window
                windowSuccesses[start] = (finishedall[end] - finishedall[start]) / windowWidthInSeconds;

                // number of requests that failed in the window
                windowFailures[start] = (failedall[end] - failedall[start]) / windowWidthInSeconds;

                // record the number of deadline missses.
                windowDeadlineFailures[start] = (deadlinefailedall[end] - deadlinefailedall[start]) / windowWidthInSeconds;

                // record the number of exception failures.
                windowExceptionFailures[start] = (exceptionfailedall[end] - exceptionfailedall[start]) / windowWidthInSeconds;

                // precondition failures.
                windowPreconditionFailures[start] = (preconditionfailedall[end] - preconditionfailedall[start]) / windowWidthInSeconds;

                // cpu metrics
                maxCpu[start] = Average(jresults[0].maxcpu, start, end);
                minCpu[start] = Average(jresults[0].mincpu, start, end);
                avgCpu[start] = Average(jresults[0].avgcpu, start, end);

                // attribute to median of clients in window, rounded to next resolution step
                windowClients[start] = RoundToMultiple(clientall[(start + end)/ 2], Resolution);

            }

            JObject results = new JObject();
            results["time"] = JToken.FromObject(windowTime);
            results["load"] = JToken.FromObject(windowClients);
            results["started"] = JToken.FromObject(windowStarts);
            results["finished"] = JToken.FromObject(windowSuccesses);
            results["failed"] = JToken.FromObject(windowFailures);
            results["exceptions"] = JToken.FromObject(windowExceptionFailures);
            results["deadline_misses"] = JToken.FromObject(windowDeadlineFailures);
            results["precondition_failures"] = JToken.FromObject(windowPreconditionFailures);
            results["finished_latencies"] = JToken.FromObject(finishedlatencies[vectorlength - 1]);
            results["max_cpu"] = JToken.FromObject(maxCpu);
            results["min_cpu"] = JToken.FromObject(minCpu);
            results["avg_cpu"] = JToken.FromObject(avgCpu);
            results["num_failed"] = JToken.FromObject(failedall[vectorlength - 1]);
            results["num_started"] = JToken.FromObject(startedall[vectorlength - 1]);
            results["num_finished"] = JToken.FromObject(finishedall[vectorlength - 1]);
            results["num_deadline_misses"] = JToken.FromObject(deadlinefailedall[vectorlength - 1]);
            results["num_exception_failures"] = JToken.FromObject(exceptionfailedall[vectorlength - 1]);
            results["num_precondition_failures"] = JToken.FromObject(preconditionfailedall[vectorlength - 1]);
            results["percent_failed"] = JToken.FromObject((double) failedall[vectorlength - 1] / (finishedall[vectorlength - 1] + failedall[vectorlength - 1]) * 100);
            results["percent_exception_failed"] = JToken.FromObject((double)exceptionfailedall[vectorlength - 1] / (finishedall[vectorlength - 1] + exceptionfailedall[vectorlength - 1]) * 100);
            results["percent_deadline_missed"] = JToken.FromObject((double)deadlinefailedall[vectorlength - 1] / (finishedall[vectorlength - 1] + deadlinefailedall[vectorlength - 1]) * 100);
            results["avg_finished_window"] = JToken.FromObject(windowSuccesses.Average());
            results["max_finished_window"] = JToken.FromObject(windowSuccesses.Max());
            results["min_finished_window"] = JToken.FromObject(windowSuccesses.Min());

            return results.ToString();
        }

        private int RoundToMultiple(double what, int resolution)
        {
            return resolution * (int)Math.Round(what / resolution);
        }

        private double Average(double[] array, int from, int to)
        {
            double sum = 0;

            int pos = from;
            while (pos < to)
                sum += array[pos ++];

            return sum / (to - from);
        }

        private class RequestLoopWrapper : IRequestLoopContext
        {

            public IRobotContext RobotContext { get; set; }

            public int RequestLoopNumber { get; set; }

            public IRobot Robot { get; set; }

            public CancellationToken CancellationToken { get; set; }

            public Task Task { get; set; }

            public string Id => $"R{RobotContext.RobotNumber:D6}-L{RequestLoopNumber:D3}";

            public int RobotNumber => RobotContext.RobotNumber;

            public void Trace(string msg)
            {
                RobotContext.Trace($"L{RequestLoopNumber:D3} {msg}");
            }

            public volatile int reqstarted;
            public volatile int reqfinished;
            public volatile int reqfailed;
            public volatile int reqdeadlinefailed;
            public volatile int reqexceptionfailed;
            public volatile int reqpreconditionfailed;

            private readonly static object finishedLatencyLockObj = new object();
            public List<double> finishedLatencies = new List<double>();

            public void RecordStarted()
            {
                Interlocked.Increment(ref reqstarted);
            }

            public void RecordDeadlineFailed()
            {
                Interlocked.Increment(ref reqdeadlinefailed);
            }

            public void RecordExceptionFailed()
            {
                Interlocked.Increment(ref reqexceptionfailed);
            }

            public void RecordPreconditionFailed()
            {
                Interlocked.Increment(ref reqpreconditionfailed);
            }

            public void RecordFinished()
            {
                Interlocked.Increment(ref reqfinished);
            }

            public void RecordFinishedLatency(double latency)
            {
                lock (finishedLatencyLockObj)
                {
                    finishedLatencies.Add(latency);
                }
            }

            public void RecordFailed()
            {
                Interlocked.Increment(ref reqfailed);
            }
        }


        static JsonSerializerSettings serializerSettings = new JsonSerializerSettings()
        {
            TypeNameHandling = TypeNameHandling.None
        };

        public async Task<string> RobotScript(Common.IRobotContext context, int robotnumber, string args)
        {
            if (args == "init")
            {
                context.Trace($"Initializing robot!");
                context.State = await InitializeRobot(context).WithTimeout(SetupTimeout, $"init robot R{robotnumber:D6}");
                context.Trace($"Robot initialized with state {context.State}");

                return "ok";
            }
            else if (args == "run")
            {
                return await Run(context, robotnumber).WithTimeout(RunTimeout, $"run robot R{robotnumber:D6}");
            }

            else if (args == "cleanup")
            {
                var robot = (IRobot)context.State;
                await robot.Cleanup().WithTimeout(CleanupTimeout, $"cleanup robot R{robotnumber:D6}");
                return "ok";
            }

            else if (args == "copylogs")
            {
                var mgmt = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);
                await mgmt.SendControlCommandToProvider(typeof(SiloAgent).FullName, SiloAgent.ProviderName, (int)SiloAgent.Commands.CopyLog, context.Coordinates);
                return "ok";
            }

            else if (args == "readcounters")
            {
                var counters = await RuntimeCounters.ReadRuntimeCounters(context.Trace);
                return JsonConvert.SerializeObject(counters, serializerSettings);
            }

            else if (args == "setloglevels")
            {
                await LogLevels.SetLogLevels((IOrleansLogLevels)this, context.Trace);
                return "ok";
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

        private async Task CallWithCatch(IRobotContext context, int requestLoop, Func<Task> body)
        {
            try
            {
                await body();
            }
            catch(Exception e)
            {
                context.Trace($"Caught exception in request loop {requestLoop}: {e}");
            }
        }


        public async Task<string> Run(IRobotContext context, int robotnumber)
        {
            IRobot robot = (IRobot)context.State;

            var requestloops = new List<RequestLoopWrapper>(MaxLoad);
            var robotscreated = 0.0;
            var endticks = HoldDuration.TotalMilliseconds / SamplingPeriod.TotalMilliseconds;
            var cooldownticks = Cooldown.TotalMilliseconds / SamplingPeriod.TotalMilliseconds;
            var reqstarted = new List<long[]>();
            var reqfinished = new List<long[]>();
            var reqfailed = new List<long[]>();
            var reqdeadlinefailed = new List<long[]>();
            var reqexceptionfailed = new List<long[]>();
            var reqpreconditionfailed = new List<long[]>();
            var reqfinishedlatencies = new List<List<double>[]>();

            var maxcpu = new List<double>();
            var mincpu = new List<double>();
            var avgcpu = new List<double>();
            MetricsCollector metricsCollector = null;
            if (context.RobotNumber == 0) // only robot 0 collects metrics
            {
                metricsCollector = await MetricsCollector.Create();
            }

            var numclients = new List<long>();
            var tcs = new TaskCompletionSource<bool>();
            var cts = new CancellationTokenSource();

            var startclients = (StartLoad / NumRobots);

            var robotsperstep = (SamplingPeriod.TotalMilliseconds * (MaxLoad - StartLoad) / RampDuration.TotalMilliseconds / NumRobots);

            Action<int> startclient = (nr) =>
            {
                var c = new RequestLoopWrapper()
                {
                    RequestLoopNumber = nr,
                    RobotContext = context,
                    CancellationToken = cts.Token
                };
                requestloops.Add(c);
                c.Task =  CallWithCatch(context, nr, () => robot.StartNewRequestLoop(c));
            };

           
            context.Trace($"startclients: {startclients} numclients: {numclients} reqestloops: {requestloops}");
            context.Trace("RobotStart");

            // start initial clients

            for (var i = 0; i < startclients; i++)
            {
                startclient((int)(robotscreated++));
            }

            context.Trace("RobotRamp");

            // Timer that gets results from the request-loops and starts new request-loops
            using (var timer = new System.Threading.Timer((object ot) =>
            {
                if (!tcs.Task.IsCompleted)
                {
                    try
                    {
                        // Get the intermediate results from the request-loops
                        if (endticks >= 0)
                            lock (reqstarted)
                            {

                                // get results
                                var c = requestloops.Count;

                                var started = new long[c];
                                var finished = new long[c];
                                var failed = new long[c];
                                var deadlinefailed = new long[c];
                                var exceptionfailed = new long[c];
                                var preconditionfailed = new long[c];
                                var finishedLatencies = new List<double>[c];

                                for (var i = 0; i < c; i++)
                                {
                                    started[i] = requestloops[i].reqstarted;
                                    finished[i] = requestloops[i].reqfinished;
                                    failed[i] = requestloops[i].reqfailed;
                                    deadlinefailed[i] = requestloops[i].reqdeadlinefailed;
                                    exceptionfailed[i] = requestloops[i].reqexceptionfailed;
                                    preconditionfailed[i] = requestloops[i].reqpreconditionfailed;

                                    // context.Trace($"Latencies so far by robot {i}: {string.Join(",", Array.ConvertAll(requestloops[i].finishedLatencies.ToArray(), x => x.ToString()))}.");

                                    finishedLatencies[i] = requestloops[i].finishedLatencies;
                                }

                                reqstarted.Add(started);
                                reqfinished.Add(finished);
                                reqfailed.Add(failed);
                                reqdeadlinefailed.Add(deadlinefailed);
                                reqexceptionfailed.Add(exceptionfailed);
                                reqpreconditionfailed.Add(preconditionfailed);
                                reqfinishedlatencies.Add(finishedLatencies);

                                // robot 0 reports CPU utilizations of silos
                                if (metricsCollector != null)
                                {
                                    avgcpu.Add(metricsCollector.AverageCpu);
                                    maxcpu.Add(metricsCollector.MaxCpu);
                                    mincpu.Add(metricsCollector.MinCpu);
                                    metricsCollector.Update(context).Ignore();
                                }

                                // context.Trace($"Latencies so far by robot: {string.Join(",", Array.ConvertAll(finishedLatencies.ToArray(), x => x.Count().ToString()))}.");

                                numclients.Add(c);
                            }

                        // End of scenario
                        context.Trace($"Each robot should run {MaxLoad / Configuration.frontends}: {robotscreated} / {MaxLoad / Configuration.frontends}.");

                        if (robotscreated >= (MaxLoad / Configuration.frontends))
                        {
                            if (endticks-- <= 0)
                            {
                                if (cooldownticks-- <= 0)
                                {
                                    tcs.TrySetResult(true);
                                }
                            }

                            return;
                        }

                        int curcount;
                        int toadd;

                        lock (robot)
                        {
                            context.Trace($"Robots created are {robotscreated}");
                            context.Trace($"Robots created per step {robotsperstep}");
                            curcount = (int)robotscreated;
                            robotscreated = Math.Min(robotscreated + robotsperstep, (int)(MaxLoad / Configuration.frontends));

                            //robotscreated += robotsperstep;
                            toadd = (int)robotscreated - curcount; // may be zero if fractional
                            //robotscreated += toadd;
                            context.Trace($"Need to add {toadd} robots to reach: {robotscreated}!");
                        }

                        if (toadd > 0)
                        {
                            // add and start the new request loops
                            context.Trace($"Adding {toadd} new request loops ({curcount}...{curcount + toadd - 1} at {DateTime.UtcNow}");

                            for (var i = 0; i < toadd; i++)
                            {
                                try
                                {
                                    // context.Trace($"Starting loop {curcount + i}!");
                                    startclient(curcount + i);
                                }
                                catch (Exception e)
                                {
                                    context.Trace("Error while creating new request loop: " + e.ToString());
                                    tcs.TrySetException(e);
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
                timer.Change(0, (int)SamplingPeriod.TotalMilliseconds);

                await tcs.Task.WithTimeout(RunTimeout, "run ticks");

                if(metricsCollector != null)
                {
                    avgcpu.Add(metricsCollector.AverageCpu);
                    maxcpu.Add(metricsCollector.MaxCpu);
                    mincpu.Add(metricsCollector.MinCpu);
                }

                // cancel the request loops
                cts.Cancel();

                // wait for all request loops to be shut down
                await Task.WhenAll(requestloops.Select(mr => mr.Task)).WithTimeout(TimeSpan.FromMinutes(1), "stop request loops");

                // return aggregate results for each round
                return JsonConvert.SerializeObject(new RobotResult
                {
                    numclients = numclients.ToArray(),
                    finished = reqfinished.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    failed = reqfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    started = reqstarted.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    deadlinefailed = reqdeadlinefailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    exceptionfailed = reqexceptionfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    preconditionfailed = reqpreconditionfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    finishedlatencies = reqfinishedlatencies.Select((ns) => ns.Aggregate(new List<double>(), (a, n) => a.Concat(n).ToList())).ToArray(),
                    maxcpu = maxcpu.Skip(1).ToArray(),
                    mincpu = mincpu.Skip(1).ToArray(),
                    avgcpu = avgcpu.Skip(1).ToArray()
                });
            }
        }

        private class MetricsCollector
        {
            public double MaxCpu { get; private set; }
            public double MinCpu { get; private set; }
            public double AverageCpu { get; private set; }


            private IManagementGrain mgtgrain;
            private SiloAddress[] silos;
            private int count;

            public static async Task<MetricsCollector> Create()
            {
                var mgtgrain = GrainClient.GrainFactory.GetGrain<IManagementGrain>(0);
                var silos = (await mgtgrain.GetHosts(true)).Keys.ToArray();
                return new MetricsCollector()
                {
                    mgtgrain = mgtgrain,
                    silos = silos
                };
            }

            public async Task Update(IRobotContext context)
            {
                count++;

                context.Trace($"RuntimeStatistics {count}: Collect");

                var all = (await mgtgrain.GetRuntimeStatistics(silos)).Select(stats => stats.CpuUsage).ToList();

                MaxCpu = all.Max();
                MinCpu = all.Min();
                AverageCpu = all.Average();        
                
                context.Trace($"RuntimeStatistics {count}: Received all=[{string.Join(", ", all.Select(x => x.ToString()))}] max={MaxCpu} min={MinCpu} avg={AverageCpu}");
            }
        }

        


        #endregion
    }



}
