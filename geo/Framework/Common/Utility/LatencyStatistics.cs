using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public static class LatencyStatistics
    {

        private static bool PrintEvolutionInConductor = false;
        private static bool PrintStatsInConductor = false;

        /// <summary>
        /// Computes latency statistics and adds them to the specified json results object.
        /// </summary>
        public static void SummarizeStatistics(
            JObject results, 
            IConductorContext context, 
            Dictionary<string, double[,]> measurements, 
            int clients, 
            int rounds, 
            int requested_skip, 
            int max_skip, 
            int chop
            )
        {
            foreach(var s in Stats)
            {
                results[s] = new JArray();
            }

            foreach (var kvp in measurements)
            {
                string metric = kvp.Key;
                double[,] latenciesbyround = kvp.Value;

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

                LatencyStatistics.computestats(latenciesbyround, requested_skip, clients, rounds - chop,
                    out totalcount, out mean, out q1, out q3, out min, out max, out stddev,
                    out variance, out stderr, out median, out mad);

                // compute segments
                var diff_overtime = new List<double>();
                int suggested_skip = 0;
                int till_steady = 3;
                int localcount = 0;
                {
                    double sum5 = 0;
                    int count5 = 0;
                    double var5 = 0;

                    for (int j = 0; j < rounds; j++)
                    {
                        {
                            double sum = 0;
                            int count = 0;
                            double var = 0;

                            for (int i = 0; i < clients; i++)
                            {
                                var x = latenciesbyround[j, i];

                                // only positive measurements count - zero means we did not get a result
                                if (x > 0)
                                {
                                    sum += x;
                                    count++;
                                    localcount++;
                                    var delta = mean - x;
                                    var += delta * delta;
                                }
                            }

                            if (till_steady > 0)
                            {
                                var diff = Math.Abs((sum / count) - mean);
                                if (diff < stddev / Math.Sqrt(clients))
                                    till_steady--;
                                if (till_steady == 0)
                                    suggested_skip = j;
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

                ((JArray)results["metric"]).Add(metric);
                ((JArray)results["median"]).Add(median);
                ((JArray)results["mean"]).Add(mean);
                //((JArray)results["stddev"]).Add(stddev);
                //((JArray)results["stderr"]).Add(stderr);
                //((JArray)results["mad"]).Add(mad);
                ((JArray)results["q1"]).Add(q1);
                ((JArray)results["q3"]).Add(q3);
                ((JArray)results["min"]).Add(min);
                ((JArray)results["max"]).Add(max);
                ((JArray)results["count"]).Add(localcount);

                // report temporal evolution stats
                if (PrintEvolutionInConductor)
                {
                    context.Trace(string.Format("{3,-22}5-round-distance-from-mean=[{0}], stderr={1:G3}, skip=(suggested:{2},actual:{4})",
                        string.Join(",", diff_overtime.Select(d => d.ToString("G3"))),
                        stddev / Math.Sqrt(clients * 5),
                        suggested_skip,
                        metric,
                        requested_skip));
                }

                if (PrintStatsInConductor)
                {
                    // report stats
                    context.Trace(string.Format("{8,-22}min={0:G3} median={1:G3} mean={2:G3} max={3:G3} mad={4:G3} stddev={5:G3} variance={6:G3} stderr={7:G3} count={8:G3}",
                    min, median, mean, max, mad, stddev, variance, stderr, localcount,
                    metric));
                }
            }
        }

        public static IEnumerable<string> Stats {
            get {
                yield return "metric";
                yield return "median";
                yield return "mean";
                //yield return "stddev";
                //yield return "stderr";
                //yield return "mad";
                yield return "q1";
                yield return "q3";
                yield return "min";
                yield return "max";
                yield return "count";
            }
        }

      

        public static void computestats(double[,] latenciesbyround, int skip, int robots, int rounds, out int count, out double mean, out double q1, out double q3, out double min, out double max, out double stddev, out double variance, out double stderr, out double median, out double mad)
        {
            // compute mean, median, min, max
            double sum = 0;
            count = 0;
            var vals = new List<double>();
            for (int j = skip; j < rounds; j++)
                for (int i = 0; i < robots; i++)
                {
                    var x = latenciesbyround[j, i];
                    if (x > 0)
                    {
                        sum += x;
                        count++;
                        vals.Add(x);
                    }
                }
            if (count == 0)
            {
                mean = double.NaN;
                median = double.NaN;
                min = double.NaN;
                max = double.NaN;
                stddev = double.NaN;
                stderr = double.NaN;
                variance = double.NaN;
                mad = double.NaN;
                q1 = double.NaN;
                q3 = double.NaN;
                return;
            }
            mean = sum / count;
            while (vals.Count < 8)
            {
                vals.AddRange(vals.ToArray()); // math below blows up if we don't have enought entries
            }
            vals.Sort();
            median = (vals[(vals.Count - 1) / 2] + vals[vals.Count / 2]) / 2;
            min = vals[0];
            max = vals[vals.Count - 1];
            
                // https://en.wikipedia.org/wiki/Quartile
                if (vals.Count % 2 == 0)
                {
                    var mid = vals.Count / 2;
                    q1 = (vals[(mid - 1) / 2] + vals[mid / 2]) / 2;
                    q3 = (vals[mid + ((mid - 1) / 2)] + vals[mid + (mid / 2)]) / 2;
                }
                else if (vals.Count % 4 == 1)
                {
                    var n = vals.Count / 4;
                    q1 = .25 * vals[n] + .75 * vals[n + 1];
                    q3 = .75 * vals[3 * n + 1] + .25 * vals[3 * n + 2];
                }
                else // (vals.Count % 4 == 3)
                {
                    var n = vals.Count / 4;
                    q1 = .75 * vals[n + 1] + .25 * vals[n + 2];
                    q3 = .25 * vals[3 * n + 2] + .75 * vals[3 * n + 3];
                }
            

            //compute stddev and mad (excluding skip)
            double var = 0.0;
            var absdev = new List<double>();
            for (int j = skip; j < rounds; j++)
                for (int i = 0; i < robots; i++)
                {
                    var x = latenciesbyround[j, i];
                    if (x >= 0)
                    {
                        var delta = mean - x;
                        var += delta * delta;
                        absdev.Add(Math.Abs(delta));
                    }
                }
            variance = var / (count - 1);
            stddev = Math.Sqrt(variance);
            stderr = stddev / Math.Sqrt(count);
            absdev.Sort();
            mad = (absdev[(absdev.Count - 1) / 2] + absdev[absdev.Count / 2]) / 2;
        }

    }

}
