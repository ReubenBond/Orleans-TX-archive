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
using Size.Interfaces;
using System.Diagnostics;
using System.Threading;
using Newtonsoft.Json.Converters;

namespace Size.Benchmarks
{
    class SizeScenario : IScenario
    {
        public class Params
        {
            // how many reader and writer robots
            public int readers { get; set; }
            public int writers { get; set; }

            // number of grains
            public int grains { get; set; }

            // duration
            public int secs { get; set; }

            // warmup duration
            public int warmup { get; set; }

            // size of state, read ops, and write ops (expressed as exponents to base 2)
            public int statesize { get; set; }
            public int readsize { get; set; }
            public int writesize { get; set; }

            // desired hit rate for cache
            public int hitspermiss { get; set; }

            // grain type to use 
            public string graintype { get; set; }

            // group prefix
            public string group { get; set; }

            // skip unloading phase
            public bool noUnload { get; set; }

            public bool traceGrains { get; set; }

            // whether to start the robots staggered
            public bool stagger { get; set; }

            public int randomseed { get; set; }
            public int randomseedoffset { get; set; }

            // threshold on (Iglewicz and Hoaglin)-adjusted zscore for outlier removal, or zero if none
            public double outlierthreshold { get; set; }

            // get statistics for replicated grains
            public bool collectGrainStats { get; set; }

            // preload method
            [JsonConverter(typeof(StringEnumConverter))]
            public PreloadMethod preload { get; set; }

            // approximate time spent on preloading
            public int preloadtime { get; set;}

            // choose subset of datacenters (this is read by conductor)
            public int[] selectdcs { get; set;  }

            // delay before sending back robot results
            public int sendbackdelay { get; set; }

            // grain selection method
            [JsonConverter(typeof(StringEnumConverter))]
            public TargetDistribution.Kind targetdistribution { get; set; }

            // threshold above which requests are not counted for throughput
            public int latencythreshold { get; set; }

            public override string ToString()
            {
                return string.Format("{9}{0}readers-{1}writers-{2}grains-{3}secs-size={4},{5},{6}-{10}-{8}",
                   readers, writers, grains, secs, statesize, readsize, writesize, hitspermiss, graintype,
                   string.IsNullOrEmpty(group) ? "" : (group + "-"),
                   targetdistribution);
            }
        };

        public enum PreloadMethod
        {
          All,
          None,
          SameRobot,
          SameDataCenter,
          RemoteDataCenter
        }


        public Params parameters;

        public string JsonParameters
        {
            get { return JsonConvert.SerializeObject(parameters); }
        }



        public SizeScenario(string group, int readers, int writers, int grains, int secs, int statesize, int readsize, int writesize, int hitspermiss, string graintype)
        {
            this.parameters = new Params()
            {
                readers = readers,
                writers = writers,
                grains = grains, 
                secs = secs,
                statesize = statesize,
                readsize = readsize,
                writesize = writesize,
                hitspermiss = hitspermiss, 
                graintype = graintype,
                group = group,
            };
            FixParameters(0);
        }

        public SizeScenario(string json, int seed)
        {
            this.parameters = JsonConvert.DeserializeObject<Params>(json);
            FixParameters(seed);
        }


        public void FixParameters(int seed)
        {
            // randomize if no seed explicitly specified
            if (parameters.randomseed == 0)
            {
                parameters.randomseed = new Random(seed + parameters.randomseedoffset).Next();
            }

            // be conservative if there is no specified sendbackdelay
            if (parameters.sendbackdelay == 0)
                parameters.sendbackdelay = 8000;
        }

        public string Name
        {
            get { return parameters.ToString(); }
        }

        public int NumRobots
        {
            get { return Math.Max(parameters.readers + parameters.writers, NumLoaderRobots); }
        }

        private int NumLoaderRobots
        {
            get {
                switch (parameters.preload)
                {
                    case PreloadMethod.None:
                        return 0;
                    case PreloadMethod.All:
                        return Math.Max(60, 60 * (parameters.grains / 12000)); // must be divisible by number data centers
                    default:
                        return parameters.readers + parameters.writers;
                }
            }   
        }

        private string FullGrainName
        {
            get { return "Size.Grains." + parameters.graintype;  }
        }

 
      

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            try
            {
                JObject results = null;
                string returnedresult = null;

                var dcs = context.DataCenters;
                if (dcs.Length < 1)
                    return "error ; no data centers";

                // run loader robots
                if (parameters.preload != PreloadMethod.None)
                {
                    context.Trace(string.Format("Running {0} Loader Robots...", NumLoaderRobots));
                    var loadertasks = new Task<string>[NumLoaderRobots];
                    for (int i = 0; i < loadertasks.Length; i++)
                        loadertasks[i] = context.RunRobot(i, "load " + dcs.Length);

                    await Task.WhenAll(loadertasks);

                    // check results
                    for (int i = 0; i < NumLoaderRobots; i++)
                    {
                        var result = loadertasks[i].Result;

                        if (result.StartsWith("ok"))
                            continue;

                        if (result.Contains("loader hits"))
                        {
                            if (parameters.noUnload)
                                continue;

                            returnedresult = "unexpected cache hit";
                        }
                        else  
                        {
                            context.Trace("error: loader robot " + i + ": " + result);
                            returnedresult = "errors during load";
                        }

                        break;
                    }
                }
               

                if (returnedresult == null)
                {
                    await Task.Delay(1000); // leave some time for activations

                    // run reader and writer robots
                    context.Trace("Running " + parameters.readers + " Reader and " + parameters.writers + " Writer Robots...");
                    var readertasks = new Task<string>[parameters.readers];
                    var writertasks = new Task<string>[parameters.writers];
                    for (int i = 0; i < readertasks.Length; i++)
                        readertasks[i] = context.RunRobot(i, "read");
                    for (int i = 0; i < writertasks.Length; i++)
                        writertasks[i] = context.RunRobot(parameters.readers + i, "write");

                    await Task.WhenAll(readertasks);
                    await Task.WhenAll(writertasks);

                    // check results
                    var latenciesBySecond = new double[parameters.secs,parameters.readers + parameters.writers];

                    int readhits = 0;
                    int readmisses = 0;
                    int readerrors = 0;
                    double readsum = 0;
                    double readthroughput = 0;
                    for (int i = 0; i < readertasks.Length; i++)
                    {
                        var json = readertasks[i].Result;
                        RobotResult response;
                        try
                        {
                            response = JsonConvert.DeserializeObject<RobotResult>(json);
                        }
                        catch (Exception)
                        {
                           throw new Exception("Invalid response by robot " + i + ": " + readertasks[i].Result);
                        }
                        for (int j = 0; j < parameters.secs; j++)
                        {
                            if (j >= response.latencies.Count)
                            {
                                latenciesBySecond[j, i] = -1;
                                continue;
                            }
                            var x = response.latencies[j];
                            if (x < 0) {
                                readmisses++;
                                latenciesBySecond[j,i]=-x;
                                readsum += -x;
                            }
                            else {
                                readhits++;
                                latenciesBySecond[j,i]=x;
                                readsum += x;
                            }
                        }
                        readerrors += response.errors;
                        readthroughput += response.throughput;
                    }

                    int writehits = 0;
                    int writemisses = 0;
                    int writeerrors = 0;
                    double writesum = 0;
                    double writethroughput = 0;
                    for (int i = 0; i < writertasks.Length; i++)
                    {
                        var json = writertasks[i].Result;
                        var response = JsonConvert.DeserializeObject<RobotResult>(json);
                        for (int j = 0; j < parameters.secs; j++)
                        {
                            if (j >= response.latencies.Count)
                            {
                                latenciesBySecond[j, parameters.readers + i] = -1;
                                continue;
                            }
                            var x = response.latencies[j];
                            if (x < 0)
                            {
                                writemisses++;
                                latenciesBySecond[j,parameters.readers + i] = -x;
                                writesum += -x;
                            }
                            else {
                                writehits++;
                                latenciesBySecond[j,parameters.readers + i] = x;
                                writesum += x;
                            }
                        }
                        writeerrors += response.errors;
                        writethroughput += response.throughput;
                    }
                    context.Trace(string.Format("Reads={0} ({1} hits, {2} misses, {3} errors), Writes={4} ({5} hits, {6} misses, {7} errors)",
                        readhits + readmisses + readerrors,
                        readhits,
                        readmisses,
                        readerrors,
                        writehits + writemisses + writeerrors,
                        writehits,
                        writemisses,
                        writeerrors));

                    // include parameters in results
                    results = JsonConvert.DeserializeObject<JObject>(this.JsonParameters);

                    results["read_hits"] = readhits;
                    results["read_misses"] = readmisses;
                    results["write_hits"] = writehits;
                    results["write_misses"] = writemisses;
                    results["read_errors"] = readerrors;
                    results["write_errors"] = writeerrors;
                    results["read_avg"] = readsum / (readhits + readmisses);
                    results["write_avg"] = writesum / (writehits + writemisses);

                    reportThroughput(results, context, "read", readthroughput);
                    reportThroughput(results, context, "write", writethroughput);

                    // iterate to validate warmup setting, if warmup is asked for
                    // and generate more detailed statistics in this case
                    if (parameters.warmup > 0)
                    {
                        int trywarmup;
                        int suggestedwarmup = parameters.warmup;
                        do
                        {
                            trywarmup = suggestedwarmup;
                            suggestedwarmup = reportLatencyMeansAndDevs(results, context, latenciesBySecond, trywarmup);

                        } while (trywarmup < suggestedwarmup);
                    }

                    reportThroughput(results, context, "combined", readthroughput + writethroughput);
                }

                if (parameters.collectGrainStats && returnedresult == null)
                {
                    context.Trace("Running Stats Robots...");
                    var collectortasks = new Task<string>[NumLoaderRobots];
                    for (int i = 0; i < collectortasks.Length; i++)
                        collectortasks[i] = context.RunRobot(i, "collect " + dcs.Length);

                    StatResult r = null;

                    await Task.WhenAll(collectortasks);

                    // check results
                    for (int i = 0; i < NumLoaderRobots; i++)
                    {
                        var s = collectortasks[i].Result;
                        if (s != "null")
                        {
                            var result = JsonConvert.DeserializeObject<StatResult>(s);
                            if (r == null)
                                r = result;
                            else
                                r.Merge(result);
                        }
                    }

                    reportLatency(results, context, "stabilization", r.stabilizationLatenciesInMsecs);
                    foreach (var kvp in r.eventCounters)
                        results[kvp.Key] = kvp.Value;
                }

                if (parameters.preload == PreloadMethod.All 
                    && !parameters.noUnload && returnedresult == null)
                {
                    context.Trace("Running Unloader Robots...");
                    var unloadertasks = new Task<string>[NumLoaderRobots];
                    for (int i = 0; i < unloadertasks.Length; i++)
                        unloadertasks[i] = context.RunRobot(i, "unload");

                    await Task.WhenAll(unloadertasks);

                    // check results
                    for (int i = 0; i < NumLoaderRobots; i++)
                    {
                        var result = unloadertasks[i].Result;
                        if (result != "ok")
                        {
                            context.Trace("error: unloader robot " + i + ": " + result);
                            returnedresult = "error";
                        }
                    }
                }
            
                returnedresult = results.ToString();

                return returnedresult;
            }
            catch (Exception e)
            {
                context.Trace("Exception in conductor: " + e);
                return "error";
            }

        }

       
        private int reportLatencyMeansAndDevs(JObject results, IConductorContext context, double[,] latenciesbysecond, int warmup)
        {
            int totalcount;
            double mean;
            double q1;
            double q3;
            double stddev;
            double variance;
            double stderr;
            double median;
            double mad;
            double min;
            double max;

            Statistics.computestats(latenciesbysecond, warmup, parameters.readers + parameters.writers, parameters.secs, out totalcount, out mean, out q1, out q3, out min, out max, out stddev, out variance, out stderr, out median, out mad);

            // compute segments
            var diff_overtime = new List<double>();
            int suggested_warmup = 0;
            int till_steady = 3;
            {
                double sum5 = 0;
                int count5 = 0;
                double var5 = 0;

                for (int j = 0; j < parameters.secs; j++)
                {
                    {
                        double sum = 0;
                        int count = 0;
                        double var = 0;

                        for (int i = 0; i < parameters.readers + parameters.writers; i++)
                        {
                            var x = latenciesbysecond[j, i];
                            if (x >= 0)
                            {
                                sum += x;
                                count++;
                                var delta = mean - x;
                                var += delta * delta;
                            }
                        }

                        if (till_steady > 0)
                        {
                            var diff = Math.Abs((sum / count) - mean);
                            if (diff < stddev / Math.Sqrt(parameters.readers + parameters.writers))
                                till_steady--;
                            if (till_steady == 0)
                                suggested_warmup = j;
                        }

                        sum5 += sum;
                        count5 += count;
                        var5 += var;
                    }

                    // determine segment stats
                    if (j % 5 == 4 && count5 > 0)
                    {
                        diff_overtime.Add((sum5 / count5) - mean);
                        sum5 = 0;
                        count5 = 0;
                        var5 = 0;
                    }
                }
            }


            if (suggested_warmup > warmup)
            {
                // limit to at most double initially specified warmup
                if (suggested_warmup > parameters.warmup * 2)
                    suggested_warmup = parameters.warmup * 2;

                if (suggested_warmup > warmup)
                {
                    context.Trace(string.Format("auto-adjust warmup {0} -> {1}", warmup, suggested_warmup));
                    return suggested_warmup; // return here since we will rerun the whole thing
                }
            }

            // record results
            results["latency_warmup"] = warmup;
            results["latency_suggestedwarmup"] = suggested_warmup;

            results["latency_median"] = median;
            results["latency_mean"] = mean;
            results["latency_stddev"] = stddev;
            results["latency_stderr"] = stderr;
            results["latency_mad"] = mad;
            results["latency_q1"] = q1;
            results["latency_q3"] = q3;
            results["latency_min"] = min;
            results["latency_max"] = max;
            results["latency_count"] = totalcount;


            // report temporal evolution stats
            context.Trace(string.Format("Latency: diff over time [{0}], stderr={1:G3}, suggestedwarmup={2}",
                string.Join(",", diff_overtime.Select(d => d.ToString("G3"))),
                stddev / Math.Sqrt((parameters.readers + parameters.writers) * 5),
                suggested_warmup));

            // report stats
            context.Trace(string.Format("Latency:              min={0:G3} median={1:G3} mean={2:G3} max={3:G3} mad={4:G3} stddev={5:G3} variance={6:G3} stderr={7:G3} ",
                min, median, mean, max, mad, stddev, variance, stderr));

            if (parameters.outlierthreshold > 0)
            {
                var outliers = Statistics.removeoutliers(latenciesbysecond, warmup, parameters.readers + parameters.writers, parameters.secs, parameters.outlierthreshold, mean, stddev);

                if (outliers.Count > 0)
                {
                    // rerun stats
                    Statistics.computestats(latenciesbysecond, warmup, parameters.readers + parameters.writers, parameters.secs, out totalcount, out mean, out q1, out q3, out min, out max, out stddev, out variance, out stderr, out median, out mad);

                    context.Trace(string.Format("            outliers: [{0}]",
                        string.Join(",", outliers.Select(d => d.ToString("G3")))));

                    // report stats without outliers
                    context.Trace(string.Format("Latency w/o outliers: min={0:G3} median={1:G3} mean={2:G3} max={3:G3} mad={4:G3} stddev={5:G3} variance={6:G3} stderr={7:G3} ",
                       min, median, mean, max, mad, stddev, variance, stderr));

                }

                results["latency_outliers"] = outliers.Count;
                results["latency_wo_median"] = median;
                results["latency_wo_mean"] = mean;
                results["latency_wo_stddev"] = stddev;
                results["latency_wo_stderr"] = stderr;
                results["latency_wo_mad"] = mad;
                results["latency_wo_q1"] = q1;
                results["latency_wo_q3"] = q3;
                results["latency_wo_min"] = min;
                results["latency_wo_max"] = max;
                results["latency_wo_count"] = totalcount;
            }

            return suggested_warmup;
        }

        private void reportLatency(JObject results, IConductorContext context, string what, List<float> latencies)
        {
            results[what + "_count"] = latencies.Count;
            if (latencies.Count() > 0)
            {
                latencies.Sort(); 
                var avg = latencies.Average();
                var min = latencies[0];
                var max = latencies[latencies.Count - 1];
                var p50 = latencies[getNearestRankForPercentile(latencies.Count(), 50)];
                var p90 = latencies[getNearestRankForPercentile(latencies.Count(), 90)];
                var p95 = latencies[getNearestRankForPercentile(latencies.Count(), 95)];

                string dist = string.Format("{{min:{0}, 50th:{1}, 90th:{2}, 95th:{3}, max:{4}}}", min, p50, p90, p95, max);

                context.Trace(string.Format("{0} Latency in msec Average={1}", what, avg));
                context.Trace(string.Format("{0} Latency Distribution {1}", what, dist));

                results[what + "_avg"] = avg;
                results[what + "_count"] = latencies.Count;
                results[what + "_dist"] = dist;
                //results[what + "_min"] = min;
                //results[what + "_max"] = max; 
                //results[what + "_p50"] = p50;
                //results[what + "_p90"] = p90;
                //results[what + "_p95"] = p95;    
            }
        }

        private void reportThroughput(JObject results, IConductorContext context, string what, double tp)
        {
            if (tp != 0)
            {
                context.Trace(string.Format("{0} Throughput in req/sec = {1}", what, tp));
                results[what + "_throughput"] = tp;
            }
        }

        private int getNearestRankForPercentile(int size, float percentile)
        {
            if (percentile > 100)
            {
                percentile = 100;
            }
            else if (percentile < 0)
            {
                percentile = 0;
            }
            int rank = (int)(percentile * size / 100);
            if (rank > size)
            {
                rank = size;
            }
            return rank;
        }

   


        public Task<string> RobotScript(IRobotContext context, int robotnumber, string args)
        {
            if (args.StartsWith("load"))
            {
                if (parameters.preload == PreloadMethod.All)
                   return RunFullLoader(context, robotnumber, int.Parse(args.Substring(5)));
                else
                   return RunPreloadSequence(context, robotnumber, int.Parse(args.Substring(5)));
            }
            else if (args.StartsWith("collect"))
                return RunCollector(context, robotnumber, int.Parse(args.Substring(8)));
            if (args == "unload")
                return RunUnLoader(context, robotnumber);
            else if (args == "read")
                return RunRobot(context, robotnumber, true);
            else if (args == "write")
                return RunRobot(context, robotnumber, false);

            throw new NotImplementedException("invalid robot parameter");
        }

        public async Task<string> RunFullLoader(IRobotContext context, int number, int numdcs)
        {
            int hits = 0;
            for (int j = 0; j < parameters.grains * numdcs; j++)
                if (j % NumLoaderRobots == number)
                {
                    var i = j / numdcs;

                    var grain = GrainClient.GrainFactory.GetGrain<ISizeGrain>(i,FullGrainName);
                    if (parameters.traceGrains)
                        context.Trace(string.Format("preload G{0:D7} {1}", i, grain.ToString()));
                    bool deact = (parameters.hitspermiss == int.MaxValue) ? false : (number % (parameters.hitspermiss + 1) == parameters.hitspermiss);
                    var hit = false;
                    try
                    {
                        hit = await grain.Write(RandomBytes.GetRandomByteArray(1 << parameters.statesize), deact ? 0 : int.MaxValue, parameters.collectGrainStats);
                    }
                    catch (Exception e)
                    {
                        return "error: loader exception: cannot write grain: " + e;
                    }
                    if (hit) hits++;
                }

            if (hits > 0)
                return "error: loader hits " + hits + " times in cache";
            else
                return "ok";
        }

        private int number_grains_to_preload()
        {
            switch (parameters.targetdistribution)
            {
                case TargetDistribution.Kind.Fixed:
                case TargetDistribution.Kind.FixedPlusOne:
                case TargetDistribution.Kind.FixedRandomRange:
                    return 1;
                case TargetDistribution.Kind.CycleTwo:
                    return 2;
                case TargetDistribution.Kind.CycleFive:
                    return 5;
                case TargetDistribution.Kind.CycleTen:
                    return 10;
                case TargetDistribution.Kind.CycleThirty:
                    return 30;

                default: return parameters.secs;
            }
        }
        private TimeSpan RandomizeTimespan(Random random, TimeSpan value)
        {
            return TimeSpan.FromMilliseconds(value.TotalMilliseconds * (0.9 + (random.NextDouble() * 0.1)));
        }


        public async Task<string> RunPreloadSequence(IRobotContext context, int number, int numdcs)
        {

            // translate robot number depending on spec
            int robotnumber;
            switch (parameters.preload)
            {
                case PreloadMethod.SameRobot:
                    robotnumber = number;
                    break;
                case PreloadMethod.SameDataCenter:
                    robotnumber = (number + numdcs) % (parameters.readers + parameters.writers);
                    break;
                case PreloadMethod.RemoteDataCenter:
                    robotnumber = (number + 1) % (parameters.readers + parameters.writers);
                    break;
                default:
                    return "error: invalid preload method";
            }

            // go through same sequence of accesses as during main test

            var targetdistribution = new TargetDistribution(parameters.targetdistribution, robotnumber, parameters.readers + parameters.writers, parameters.grains, parameters.randomseed);
            int hits = 0;
            var random = new Random(number);
            var numgrains = number_grains_to_preload();
            var startupdelay = random.Next(numgrains <= 1 ? parameters.preloadtime : (parameters.preloadtime / 3));
            var period = TimeSpan.FromMilliseconds((parameters.preloadtime - startupdelay) / numgrains);

            if (startupdelay > 0)
                await Task.Delay(startupdelay);

            for (int i = 0; i < numgrains; i++)
            {
                var target = targetdistribution.Next();
                var grain = GrainClient.GrainFactory.GetGrain<ISizeGrain>(target, FullGrainName);


                try
                {

                    if (parameters.traceGrains)
                       context.Trace(string.Format("preload G{0:D7} {1}", target, grain.ToString()));

                    var hit = await grain.Write(RandomBytes.GetRandomByteArray(1 << parameters.statesize), parameters.hitspermiss, parameters.collectGrainStats);
                    if (hit) hits++;

                    if (parameters.preloadtime > 0)
                        await Task.Delay(RandomizeTimespan(random, period));
                }
                catch (Exception e)
                {
                    return "error: loader exception: cannot write grain: " + e;
                }
            }



            return "ok: loader hits " + hits + " times";
        }

        public async Task<string> RunCollector(IRobotContext context, int number, int numdcs)
        {
            StatResult r = null;

            for (int j = 0; j < parameters.grains * numdcs; j++)
                if (j % NumLoaderRobots == number)
                {
                    var i = j / numdcs;

                    var grain = GrainClient.GrainFactory.GetGrain<ISizeGrain>(i, FullGrainName);
                    
                    try
                    {
                        var s = await grain.Collect();
                        if (r == null) 
                            r = s;
                        else
                            r.Merge(s);
                    }
                    catch (Exception e)
                    {
                        return "collector exception: cannot contact grain: " + e;
                    }
                    
                }

            return JsonConvert.SerializeObject(r);
        }


        public async Task<string> RunUnLoader(IRobotContext context, int number)
        {
            for (int i = 0; i < parameters.grains; i++)
                if (i % NumLoaderRobots == number)
                {
                    var grain = GrainClient.GrainFactory.GetGrain<ISizeGrain>(i, FullGrainName);
                    try
                    {
                        var hit = await grain.Write(RandomBytes.GetRandomByteArray(0), 0);
                    }
                    catch (Exception e)
                    {
                        return "unloader exception: cannot write grain: " + e;
                    }
                }
            return "ok";
        }

        public int skippedseconds(int number)
        {
            if (parameters.graintype == "Blank")
                return parameters.secs;
            if (!parameters.stagger)
                return 0;
            if (number < parameters.readers)
            {
                return (parameters.secs * number) / parameters.readers;
            }
            else
            {
                return (parameters.secs * (number - parameters.readers)) / parameters.writers;
            }
        }

        public async Task<string> RunRobot(IRobotContext context, int number, bool isreader)
        {
            var result = new RobotResult()
            {
                latencies = new List<float>(),
                errors = 0
            };

           var robottimer = new Stopwatch();
           var requesttimer = new Stopwatch();
           var issuetimer = new Stopwatch();
           var random = new Random(number ^ parameters.randomseed);
           var targetdistribution = new TargetDistribution(parameters.targetdistribution, number, parameters.readers + parameters.writers, parameters.grains, parameters.randomseed);

           // delay each robot by a random delay so we don't have unrealistic request rate spike
           await Task.Delay(random.Next(1000));

           issuetimer.Start();

           robottimer.Start();

           var numrequests = 0;

            while (numrequests < parameters.secs &&
                   robottimer.ElapsedMilliseconds / 1000 < parameters.secs)
            {
                // target a random grain
                var target = targetdistribution.Next();

                if (numrequests >= skippedseconds(number))
                    try
                    {
                        var grain = GrainClient.GrainFactory.GetGrain<ISizeGrain>(target, FullGrainName);

                        if (parameters.traceGrains)
                            context.Trace(string.Format("access G{0:D7} {1}", target, grain.ToString()));

                        //if (parameters.stagger)
                        //    result.starts.Add((int)issuetimer.ElapsedMilliseconds);

                        if (isreader)
                        {
                            // reader robot makes a random read request
                            var length = 1 << parameters.readsize;
                            requesttimer.Start();
                            var response = await grain.Read(length, parameters.hitspermiss);
                            requesttimer.Stop();
                            if (response.Content == null || response.Content.Length != length)
                            {
                                context.Trace("Incorrect read response");
                                result.errors++;
                            }
                            else
                            {
                                if (response.CacheHit)
                                    result.latencies.Add((float)requesttimer.Elapsed.TotalMilliseconds);
                                else
                                    result.latencies.Add((float)-requesttimer.Elapsed.TotalMilliseconds);
                            }
                        }
                        else
                        {
                            // writer robot makes a random edit request
                            var numbytestowrite = 1 << parameters.writesize;
                            var bytes = RandomBytes.GetRandomByteArray(numbytestowrite);
                            var offset = random.Next(1 << parameters.statesize);
                            requesttimer.Start();
                            var response = await grain.Edit(bytes, 1 << parameters.statesize, offset, parameters.hitspermiss);
                            requesttimer.Stop();
                            if (response)
                                result.latencies.Add((float)requesttimer.Elapsed.TotalMilliseconds);
                            else
                                result.latencies.Add(-(float)requesttimer.Elapsed.TotalMilliseconds);
                        }
                    }
                    catch (Exception e)
                    {
                        context.Trace("Exception in request: " + e);
                        result.errors++;
                    }

                requesttimer.Reset();

                numrequests++;

                if (numrequests < parameters.secs)
                {
                    // rate control: do not issue more than 1 request per second per robot
                    var aheadofrate = (int)(numrequests * 1000 - robottimer.ElapsedMilliseconds);
                    if (aheadofrate > 0)
                    {
                        // randomize to avoid convoying
                        aheadofrate = aheadofrate - random.Next(Math.Min(aheadofrate - 1, 100));
                        await Task.Delay(aheadofrate);
                    }
                }
            }

           robottimer.Stop();

           // delay sending results back to avoid interference with other robots on same load generator
           await Task.Delay(parameters.sendbackdelay + (parameters.readers + parameters.writers) / 3);
            
           // record actual runtime
           var elapsed = Math.Max(robottimer.ElapsedMilliseconds, 1000 * parameters.secs);

            // record throughput
            var numreqs = (parameters.latencythreshold == 0) ? result.latencies.Count
                 : result.latencies.Count(lat => lat < parameters.latencythreshold);

           result.throughput = (numreqs * 1000d) / elapsed;

           return JsonConvert.SerializeObject(result);
        }

        public string RobotServiceEndpoint(int workernumber)
        {
            throw new NotImplementedException();
        }

     
    }
}
