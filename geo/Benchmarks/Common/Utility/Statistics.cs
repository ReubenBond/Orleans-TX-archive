using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GeoBenchmarks.Common
{
    public static class Statistics
    {

        public static List<double> removeoutliers(double[,] latenciesbysecond, int skip, int robots, int rounds, double threshold, double mean, double mad)
        {
            // http://www.itl.nist.gov/div898/handbook/eda/section3/eda35h.htm

            var outliers = new List<double>();
            for (int j = skip; j < rounds; j++)
                for (int i = 0; i < robots; i++)
                {
                    var x = latenciesbysecond[j, i];
                    if (x >= 0 && Math.Abs(0.6745 * (x - mean) / mad) > threshold)
                    {
                        outliers.Add(x);
                        latenciesbysecond[j, i] = -1;
                    };
                }
            return outliers;
        }


        /// <summary>
        /// Computes latency statistics and adds them to the specified json results object, using the specified string prefix.
        /// </summary>
        /// <returns>the suggested number of rounds for skip</returns>
        public static int SummarizeLatencyAndComputeSuggestedSkip(JObject results, string prefix, IConductorContext context, double[,] latenciesbysecond, int clients, int rounds, int requested_skip, int max_skip, int chop)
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

            Statistics.computestats(latenciesbysecond, requested_skip, clients, rounds - chop,
                out totalcount, out mean, out q1, out q3, out min, out max, out stddev,
                out variance, out stderr, out median, out mad);

            // compute segments
            var diff_overtime = new List<double>();
            int suggested_skip = 0;
            int till_steady = 3;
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


            if (suggested_skip > requested_skip)
            {
                // limit to at most double initially specified warmup
                if (suggested_skip > max_skip)
                    suggested_skip = max_skip;

                if (suggested_skip > requested_skip)
                {
                    context.Trace(string.Format("{2} auto-adjust warmup {0} -> {1}", requested_skip, suggested_skip, prefix));
                    return suggested_skip; // return here since we will rerun the whole thing
                }
            }

            // record results
            results[prefix + "_skip"] = requested_skip;
            results[prefix + "_suggestedskip"] = suggested_skip;

            results[prefix + "_median"] = median;
            results[prefix + "_mean"] = mean;
            results[prefix + "_stddev"] = stddev;
            results[prefix + "_stderr"] = stderr;
            results[prefix + "_mad"] = mad;
            results[prefix + "_q1"] = q1;
            results[prefix + "_q3"] = q3;
            results[prefix + "_min"] = min;
            results[prefix + "_max"] = max;
            results[prefix + "_count"] = totalcount;


            // report temporal evolution stats
            context.Trace(string.Format("{3,-22}5-round-distance-from-mean=[{0}], stderr={1:G3}, suggestedskip={2}",
                string.Join(",", diff_overtime.Select(d => d.ToString("G3"))),
                stddev / Math.Sqrt(clients * 5),
                suggested_skip,
                prefix));

            // report stats
            context.Trace(string.Format("{8,-22}min={0:G3} median={1:G3} mean={2:G3} max={3:G3} mad={4:G3} stddev={5:G3} variance={6:G3} stderr={7:G3} ",
                min, median, mean, max, mad, stddev, variance, stderr,
                prefix));

            return suggested_skip;
        }


        public static void computestats(double[,] latenciesbysecond, int skip, int robots, int rounds, out int count, out double mean, out double q1, out double q3, out double min, out double max, out double stddev, out double variance, out double stderr, out double median, out double mad)
        {
            // compute mean, median, min, max
            double sum = 0;
            count = 0;
            var vals = new List<double>();
            for (int j = skip; j < rounds; j++)
                for (int i = 0; i < robots; i++)
                {
                    var x = latenciesbysecond[j, i];
                    if (x >= 0)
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
                    var x = latenciesbysecond[j, i];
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
