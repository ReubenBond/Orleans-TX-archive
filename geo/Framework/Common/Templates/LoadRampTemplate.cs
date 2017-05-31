using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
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

        // name of this benchmark
        public abstract string Name { get; }

        // base parameters
        public abstract BaseParameters BaseParameters { get; }

        // starting load (= # of minirobots = # concurrent requests)
        public abstract int StartLoad { get; }

        // time to go from zero to max load
        public virtual TimeSpan RampDuration { get { return TimeSpan.FromSeconds(20); } }

        // maximum load (= # of minirobots = # concurrent requests)
        public abstract int MaxLoad { get; }

        // time to stay at max load
        public virtual TimeSpan HoldDuration { get { return TimeSpan.FromSeconds(10); } }

        // load step between reported data
        public virtual int Resolution { get; }

        // granularity of collection steps
        public virtual TimeSpan SamplingPeriod { get { return TimeSpan.FromMilliseconds(500); } }

        // how many steps to include for smoothing throughput result
        public virtual TimeSpan ThroughputWindow { get { return TimeSpan.FromSeconds(3); } }

        // timeout for robot setup
        public virtual TimeSpan SetupTimeout { get { return TimeSpan.FromMinutes(15); } }

        // timeout for experiment
        public virtual TimeSpan RunTimeout { get { return RampDuration + HoldDuration + TimeSpan.FromMinutes(15); } }

        // timeout for cleanup
        public virtual TimeSpan CleanupTimeout { get { return TimeSpan.FromMinutes(15); } }

        #endregion

        #region template specialization by subclass

        public abstract Task<IRobot> InitializeRobot(IRobotContext context);

        public interface IRobot
        {
            void StartMiniRobot(IMiniRobotContext context);

            Task Cleanup();
        }
 
        public interface IMiniRobotContext : IThroughputRecorder
        {
            int MiniRobotNumber { get; }

            CancellationToken CancellationToken { get; }

            void Trace(string msg);
        }

        public interface IThroughputRecorder
        {
            void RecordStarted();

            void RecordFinished();

            void RecordFailed();
        }

        #endregion

        #region results

        public static void GeneratePowerQueryForResults(PowerQueryBuilder pq, IEnumerable<string> resultFields)
        {

            var tpstats = new string[] { "load", "started", "finished", "failed" };
            var allfields = new List<string>();

            allfields.AddRange(resultFields);
            allfields.Add("load");
            allfields.Add("started");
            allfields.Add("finished");
            allfields.Add("failed");

            var fieldlist = string.Join(", ", allfields.Select(f => $"\"{f}\""));

            pq.Transform("Expand Content", "Table.ExpandRecordColumn", $"\"Content\", {{{fieldlist}}}, {{{fieldlist}}}");

            //    #"Added Custom" = Table.AddColumn(#"Expanded Content", "Custom", each Table.FromColumns({[m1], [m2]})),
            var statcollist = tpstats.Select(s => $"[{s}]");
            pq.Transform("Expand Metrics (1/4)", "Table.AddColumn", $"\"mtable\", each Table.FromColumns({{{string.Join(", ", statcollist)}}})");

            //    #"Expanded Custom" = Table.ExpandTableColumn(#"Added Custom", "Custom", {"Column1", "Column2"}, {"Custom.Column1", "Custom.Column2"}),
            var defaultcols = tpstats.Select((s, i) => $"\"Column{i + 1}\"");
            var tempcols = tpstats.Select((s, i) => $"\"Custom.Column{i + 1}\"");
            pq.Transform("Expand Metrics (2/4)", "Table.ExpandTableColumn", $"\"mtable\", {{{string.Join(", ", defaultcols)}}}, {{{string.Join(", ", tempcols)}}} ");

            //    #"Removed Columns" = Table.RemoveColumns(#"Expanded Custom",{"m1", "m2"}),
            var statcolnames = tpstats.Select((s) => $"\"{s}\"");
            pq.Transform("Expand Metrics (3/4)", "Table.RemoveColumns", $"{{{string.Join(", ", statcolnames)}}}");

            //    #"Renamed Columns" = Table.RenameColumns(#"Removed Columns",{{"Custom.Column1", "m1"}, {"Custom.Column2", "m2"}}),
            var renamepairs = Enumerable.Zip<string, string, string>(tempcols, statcolnames, (a, b) => $"{{{a}, {b}}}");
            pq.Transform("Expand Metrics (4/4)", "Table.RenameColumns", $"{{{string.Join(",", renamepairs)}}}");

        }

        #endregion


        #region implementation

        // one robot per front end
        public int NumRobots { get { return BaseParameters.frontends * BaseParameters.datacenters.Length; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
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
            string result;
            {
                context.Trace($"Starting load experiment (estimated duration: {RampDuration + HoldDuration})...");
                var tasks = new Task<string>[NumRobots];
                for (int i = 0; i < tasks.Length; i++)
                    tasks[i] = context.RunRobot(i, "run");
                await Task.WhenAll(tasks).WithTimeout(RunTimeout + TimeSpan.FromSeconds(10), "run").WithCancellation(token);
                context.Trace("Experiment Completed.");
                result = CollectResults(context, tasks);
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
            return result;
        }

        private class RobotResult
        {
            public long[] numclients { get; set; }
            public long[] started { get; set; }
            public long[] finished { get; set; }
            public long[] failed { get; set; }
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
            var throughputwindow = Math.Min(vectorlength - 1, (int)(ThroughputWindow.TotalMilliseconds / SamplingPeriod.TotalMilliseconds));
            var windowWidthInSeconds = throughputwindow * SamplingPeriod.TotalSeconds;
            var windowStarts = new double[vectorlength - throughputwindow];
            var windowSuccesses = new double[vectorlength - throughputwindow];
            var windowFailures = new double[vectorlength - throughputwindow];
            var windowClients = new int[vectorlength - throughputwindow];
            var buckets = Math.Min(vectorlength - throughputwindow, 100);

            for (int end = throughputwindow; end < vectorlength; end++)
            {
                var start = end - throughputwindow;

                // number of requests that started in the window
                windowStarts[start] = (startedall[end] - startedall[start]) / windowWidthInSeconds;

                // number of requests that succeeded in the window
                windowSuccesses[start] = (finishedall[end] - finishedall[start]) / windowWidthInSeconds;

                // number of requests that failed in the window
                windowFailures[start] = (failedall[end] - failedall[start]) / windowWidthInSeconds;

                // attribute to median of clients in window, rounded to next resolution step
                windowClients[start] = RoundToMultiple(clientall[(start + end)/ 2], Resolution);
            }

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(BaseParameters.ToJson());
            results["load"] = JToken.FromObject(windowClients);
            results["started"] = JToken.FromObject(windowStarts);
            results["finished"] = JToken.FromObject(windowSuccesses);
            results["failed"] = JToken.FromObject(windowFailures);

            return results.ToString();
        }

        private int RoundToMultiple(double what, int resolution)
        {
            return resolution * (int)Math.Round(what / resolution);
        }

        private class MiniRobotWrapper : IMiniRobotContext
        {

            public IRobotContext RobotContext { get; set; }
            public int MiniRobotNumber { get; set; }

            public IRobot Robot { get; set; }

            public CancellationToken CancellationToken { get; set; }

            public void Trace(string msg)
            {
                RobotContext.Trace($"minirobot R{RobotContext.RobotNumber:D6}.{MiniRobotNumber}: {msg}");
            }

            public volatile int reqstarted;
            public volatile int reqfinished;
            public volatile int reqfailed;

            public void RecordStarted()
            {
                Interlocked.Increment(ref reqstarted);
            }

            public void RecordFinished()
            {
                Interlocked.Increment(ref reqfinished);
            }

            public void RecordFailed()
            {
                Interlocked.Increment(ref reqfailed);
            }
        }

        public async Task<string> RobotScript(Common.IRobotContext context, int robotnumber, string args)
        {
            if (args == "init")
            {
                context.State = await InitializeRobot(context);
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
            else
            {
                return "invalid arg";
            }
        }


        public async Task<string> Run(Common.IRobotContext context, int robotnumber)
        {
            IRobot robot = (IRobot) context.State;

            var minirobots = new List<MiniRobotWrapper>(MaxLoad);
            var robotscreated = 0.0;
            var endticks = HoldDuration.TotalMilliseconds / SamplingPeriod.TotalMilliseconds;
            var reqstarted = new List<long[]>();
            var reqfinished = new List<long[]>();
            var reqfailed = new List<long[]>();
            var numclients = new List<long>();
            var tcs = new TaskCompletionSource<bool>();
            var cts = new CancellationTokenSource();

            var startclients = (StartLoad / NumRobots);

            var robotsperstep = (SamplingPeriod.TotalMilliseconds * (MaxLoad - StartLoad) / RampDuration.TotalMilliseconds / NumRobots);

            Action<int> startclient = (nr) =>
            {
                var c = new MiniRobotWrapper()
                {
                    MiniRobotNumber = nr,
                    RobotContext = context,
                    CancellationToken = cts.Token
                };
                minirobots.Add(c);
                robot.StartMiniRobot(c);
            };

            context.Trace("RobotStart");

            // start initial clients

            for (var i = 0; i < startclients; i++)
            {
                startclient((int) (robotscreated++));
            }

            context.Trace("RobotRamp");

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
                            numclients.Add(c);
                        }

                        // End of scenario
                        if (robotscreated >= (MaxLoad / BaseParameters.frontends))
                        {
                            if (endticks-- <= 0)
                                tcs.TrySetResult(true);

                            return;
                        }

                        int curcount;
                        int toadd;

                        lock(robot)
                        {
                            curcount = (int)robotscreated;
                            robotscreated += robotsperstep;
                            toadd = (int)robotscreated - curcount; // may be zero if fractional
                        }

                        if (toadd > 0)
                        {
                            // add and start the new mini-robots
                            context.Trace($"Adding {toadd} new clients ({curcount + 1}..{curcount + toadd} at {DateTime.UtcNow}");

                            for (var i = 0; i < toadd; i++)
                            {
                                try
                                {
                                    startclient(++curcount);
                                }
                                catch (Exception e)
                                {
                                    context.Trace("RobotError while creating new minirobot: " + e.ToString());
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
                timer.Change(0, (int) SamplingPeriod.TotalMilliseconds);

                await tcs.Task.WithTimeout(RunTimeout, "run ticks");

                // cancel the minirobots
                cts.Cancel();

                 // return aggregate results for each round
                return JsonConvert.SerializeObject(new RobotResult
                {
                    numclients = numclients.ToArray(),
                    finished = reqfinished.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    failed = reqfailed.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray(),
                    started = reqstarted.Select((ns) => ns.Aggregate(0L, (a, n) => a + n)).ToArray()
                });
            }

        }


        #endregion
    }

  

}
