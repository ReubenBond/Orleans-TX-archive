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
   

    public abstract class FixedRateTemplate : IScenario
    {

        #region parameters

        // name of this benchmark
        public abstract string Name { get; }

        // list of latency metrics to collect
        public abstract IEnumerable<string> LatencyMetrics { get; }

        // base parameters
        public abstract BaseParameters BaseParameters { get; }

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

        #endregion

        #region template specialization by subclass

        public abstract Task<IRobot> CreateRobot(IRobotContext context);

        public interface IRobotContext
        {

            int RobotNumber { get; }

            void Trace(string msg);

            void RecordLatency(string metric, float latency);
        }

        public interface IRobot
        {
            Task IssueRequest();

            Task Cleanup();
        }

        #endregion

        #region results

        public static void GeneratePowerQueryForResults(PowerQueryBuilder pq, IEnumerable<string> resultFields)
        {
            var allfields = new List<string>();

            allfields.AddRange(resultFields);
            allfields.AddRange(LatencyStatistics.Stats);

            var fieldlist = string.Join(", ", allfields.Select(f => $"\"{f}\""));

            pq.Transform("Expand Content", "Table.ExpandRecordColumn", $"\"Content\", {{{fieldlist}}}, {{{fieldlist}}}");

            //    #"Added Custom" = Table.AddColumn(#"Expanded Content", "Custom", each Table.FromColumns({[m1], [m2]})),
            var statcollist = LatencyStatistics.Stats.Select(s => $"[{s}]");
            pq.Transform("Expand Metrics (1/4)", "Table.AddColumn", $"\"mtable\", each Table.FromColumns({{{string.Join(", ", statcollist)}}})");

            //    #"Expanded Custom" = Table.ExpandTableColumn(#"Added Custom", "Custom", {"Column1", "Column2"}, {"Custom.Column1", "Custom.Column2"}),
            var defaultcols = LatencyStatistics.Stats.Select((s, i) => $"\"Column{i + 1}\"");
            var tempcols = LatencyStatistics.Stats.Select((s, i) => $"\"Custom.Column{i + 1}\"");
            pq.Transform("Expand Metrics (2/4)", "Table.ExpandTableColumn", $"\"mtable\", {{{string.Join(", ", defaultcols)}}}, {{{string.Join(", ", tempcols)}}} ");

            //    #"Removed Columns" = Table.RemoveColumns(#"Expanded Custom",{"m1", "m2"}),
            var statcolnames = LatencyStatistics.Stats.Select((s) => $"\"{s}\"");
            pq.Transform("Expand Metrics (3/4)", "Table.RemoveColumns", $"{{{string.Join(", ", statcolnames)}}}");

            //    #"Renamed Columns" = Table.RenameColumns(#"Removed Columns",{{"Custom.Column1", "m1"}, {"Custom.Column2", "m2"}}),
            var renamepairs = Enumerable.Zip<string, string, string>(tempcols, statcolnames, (a, b) => $"{{{a}, {b}}}");
            pq.Transform("Expand Metrics (4/4)", "Table.RenameColumns", $"{{{string.Join(",", renamepairs)}}}");

            pq.Transform("Add Column - Space", "Table.AddColumn", "\"Space\", each [min]");
            pq.Transform("Add Column - LeftWhisker", "Table.AddColumn", "\"LeftWhisker\", each [q1]-[min]");
            pq.Transform("Add Column - LeftBox", "Table.AddColumn", "\"LeftBox\", each [median]-[q1]");
            pq.Transform("Add Column - RightBox", "Table.AddColumn", "\"RightBox\", each [q3]-[median]");
            pq.Transform("Add Column - RightWhisker", "Table.AddColumn", "\"RightWhisker\", each [max]-[q3]");
        }

        #endregion


        #region implementation

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            string result;
            {
                context.Trace($"Setup {NumRobots} Robots at {DateTime.UtcNow}...");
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
                context.Trace("Setup Completed.");
            }
            {
                context.Trace($"Run {NumRobots} Robots at {DateTime.UtcNow}...");
                var tasks = new Task<string>[NumRobots];
                for (int i = 0; i < tasks.Length; i++)
                    tasks[i] = context.RunRobot(i, "run");
                await Task.WhenAll(tasks).WithTimeout(RunTimeout + TimeSpan.FromSeconds(10), "run robots").WithCancellation(token);
                context.Trace("Experiment Completed.");
                result = CollectResults(context, tasks);
            }
            {
                context.Trace($"Cleanup {NumRobots} Robots at {DateTime.UtcNow}...");
                var tasks = new Task<string>[NumRobots];
                for (int i = 0; i < tasks.Length; i++)
                    tasks[i] = context.RunRobot(i, "cleanup");
                await Task.WhenAll(tasks).WithTimeout(CleanupTimeout + TimeSpan.FromSeconds(10), "cleanup robots").WithCancellation(token);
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


        private int rounds { get { return (int)(Duration.TotalSeconds * Rate); } }

        private int skip { get { return (int)(Warmup.TotalSeconds * Rate); } }

        private int chop { get { return (int)(Cooldown.TotalSeconds * Rate); } }


        private string CollectResults(IConductorContext context, Task<string>[] tasks)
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
                    throw new Exception(msg);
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

            // include parameters in results
            JObject results = JsonConvert.DeserializeObject<JObject>(BaseParameters.ToJson());

            // add statistics for each latency metric into the results

            LatencyStatistics.SummarizeStatistics(results, context, latencies, NumRobots, rounds, skip, skip, chop);

            return results.ToString();
        }

        private class RobotContextWrapper : IRobotContext
        {
          
            public Common.IRobotContext context;
            public Action<string, float> recorder;

            public int RobotNumber => context.RobotNumber;

            public IRobot Robot => (IRobot) context.State;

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
                var wrapper = new RobotContextWrapper()
                {
                    context = context,
                    recorder = (m,l) => throw new InvalidOperationException("cannot record latency during setup")
                };
                context.State = await CreateRobot(wrapper).WithTimeout(SetupTimeout, $"create robot R{robotnumber:D6}");
                return "ok";
            }
            else if (args == "run")
            {
                return await Run(context, robotnumber).WithTimeout(RunTimeout, $"run robot R{robotnumber:D6}");
            }

            else if (args == "cleanup")
            {
                var wrapper = new RobotContextWrapper()
                {
                    context = context,
                    recorder = (m, l) => throw new InvalidOperationException("cannot record latency during cleanup")
                };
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
                    var wrapper = new RobotContextWrapper()
                    {
                        context = context,
                        recorder = (m, l) =>
                        {
                            if (measured.ContainsKey(m))
                                throw new Exception("must not record same latency metric twice");
                            measured[m] = l;
                        }
                    };

                    var robot = (IRobot)context.State;

                    await robot.IssueRequest().WithTimeout(RequestTimeout, $"robot R{robotnumber:D6} request {numrequests}");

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

            var serializerSettings = new JsonSerializerSettings()
            {
                TypeNameHandling = TypeNameHandling.None
            };
            return JsonConvert.SerializeObject(result, serializerSettings);
        }
    

        #endregion
    }
    
}
