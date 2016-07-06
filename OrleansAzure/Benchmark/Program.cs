using GrainInterfaces;
using Orleans;
using Orleans.Runtime.Host;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Benchmark
{
    class Driver
    {
        static void Main(string[] args)
        {
            ThreadPool.SetMinThreads(30, 100);
            ServicePointManager.DefaultConnectionLimit = 100;
            ServicePointManager.UseNagleAlgorithm = false;

            warmupPeriod = TimeSpan.FromSeconds(0);
            throughputStatistics = new StatisticsCalculator();
            latencyStatistics = new StatisticsCalculator();
            IWorkload wl = new YCSBWorkload(0, 2);
            var t = RunWorkload(wl);
            Console.ReadLine();

            TimeSpan elapsed = DateTime.UtcNow.Subtract(startTime);
            elapsed.Subtract(warmupPeriod);
            Console.WriteLine("Avg. Throughput: {0}", throughputStatistics.GetMean());
            Console.WriteLine("Standard Deviation: {0}", throughputStatistics.GetStdDev());
            Console.WriteLine("Median Latency: {0}", latencyStatistics.GetPercentile(50));
            Console.WriteLine("95%-ile Latency {0}", latencyStatistics.GetPercentile(95));
            Console.WriteLine("99%-ile Latency {0}", latencyStatistics.GetPercentile(99));
        }

        static long opsCount;
        static DateTime lastClearedTime;

        static DateTime startTime;
        static TimeSpan warmupPeriod;

        static Timer throughputTimer;

        static StatisticsCalculator throughputStatistics;
        static StatisticsCalculator latencyStatistics;

        static Thread[] workers;

        static async Task RunWorkload(IWorkload wl)
        {

            long maxOutstandingOps = 200;
            long currentOutstandingOps = 0;

            Random r = new Random();

            wl.Initialize();

            //await wl.Warmup();

            opsCount = 0;
            lastClearedTime = DateTime.UtcNow;
            startTime = DateTime.UtcNow;
            throughputTimer = new Timer(ThroughputWatcher);
            throughputTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));

            
            while (true)
            {
                if (currentOutstandingOps < maxOutstandingOps)
                {
                    int val = r.Next(100);
                    var operations = wl.GetOperations();
                    int i = 0;
                    for (i = 0; i < operations.Count; i++)
                    {
                        if (val < operations[i].FrequencyPercent)
                        {
                            break;
                        }
                        else
                        {
                            val -= operations[i].FrequencyPercent;
                        }
                    }

                    Interlocked.Increment(ref currentOutstandingOps);

                    Func<Task> task = async () =>
                    {
                        try
                        {
                            Stopwatch sw = new Stopwatch();
                            sw.Start();
                            await operations[i].Operation();
                            sw.Stop();
                            Interlocked.Increment(ref opsCount);
                            latencyStatistics.AddSample(sw.ElapsedMilliseconds);
                            /*if (sw.Elapsed < TimeSpan.FromSeconds(1))
                            {
                                await Task.Delay(TimeSpan.FromSeconds(1).Subtract(sw.Elapsed));
                            }*/
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine(e.InnerException.Message);
                        }

                        Interlocked.Decrement(ref currentOutstandingOps);
                    };

                    var temp = Task.Run(task);
                }
                else
                {
                    await Task.Delay(1);
                }
            }
        }

        static void ThroughputWatcher(object obj)
        {
            DateTime prevLastCleared = lastClearedTime;
            long opsInLastInterval = Interlocked.Exchange(ref opsCount, 0);
            lastClearedTime = DateTime.UtcNow;

            TimeSpan elapsed = DateTime.UtcNow.Subtract(prevLastCleared);
            if (DateTime.UtcNow.Subtract(startTime) > warmupPeriod)
            {
                double throughput = opsInLastInterval / elapsed.TotalSeconds;
                Console.WriteLine("Throughput: {0}", throughput);
                throughputStatistics.AddSample(throughput);
            }

            throughputTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));
        }
    }
}
