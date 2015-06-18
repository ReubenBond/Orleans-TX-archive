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
            ThreadPool.SetMinThreads(100, 100);
            ServicePointManager.DefaultConnectionLimit = 100;
            ServicePointManager.UseNagleAlgorithm = false;

            warmupPeriod = TimeSpan.FromMinutes(1);

            IWorkload wl = new YCSBWorkload(50, 400);
            var t = RunWorkload(wl);
            Console.ReadLine();

            TimeSpan elapsed = DateTime.UtcNow.Subtract(startTime);
            elapsed.Subtract(warmupPeriod);
            Console.WriteLine("Avg. Throughput: {0}", totalOpsCount / elapsed.TotalSeconds);
        }

        static long opsCount;
        static long totalOpsCount;
        static DateTime lastClearedTime;

        static DateTime startTime;
        static TimeSpan warmupPeriod;

        static Timer throughputTimer;

        static async Task RunWorkload(IWorkload wl)
        {


            long maxOutstandingOps = 500;
            long currentOutstandingOps = 0;

            Random r = new Random();

            wl.Initialize();

            //await wl.Warmup();

            opsCount = 0;
            totalOpsCount = 0;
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
                            await operations[i].Operation();
                            Interlocked.Increment(ref opsCount);
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine(e);
                        }

                        Interlocked.Decrement(ref currentOutstandingOps);
                    };

                    var temp = Task.Run(task);
                }
                else
                {
                    await Task.Delay(10);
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
                Console.WriteLine("Throughput: {0}", opsInLastInterval / elapsed.TotalSeconds);
                totalOpsCount += opsInLastInterval;
            }

            throughputTimer.Change(TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(-1));
        }
    }
}
