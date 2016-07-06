using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Benchmark
{
    class StatisticsCalculator
    {
        ConcurrentQueue<double> samplesQ = new ConcurrentQueue<double>();
        private List<double> samples = new List<double>();

        public void AddSample(double s)
        {
            samplesQ.Enqueue(s);
        }

        public double GetMean()
        {
            moveToList();
            if (samples.Count == 0)
            {
                return 0;
            }

            double total = 0;
            foreach (var s in samples)
            {
                total += s;
            }

            return total / samples.Count;
        }

        public double GetStdDev()
        {
            moveToList();
            if (samples.Count == 0)
            {
                return 0;
            }

            double mean = GetMean();

            double variance = 0;
            foreach (var s in samples)
            {
                variance += (s-mean) * (s-mean);
            }
            variance /= samples.Count;
            return Math.Sqrt(variance);
        }

        public double GetPercentile(double p)
        {
            moveToList();
            if (samples.Count == 0)
            {
                return 0;
            }
            int index = (int) Math.Ceiling(p * samples.Count / 100);
            if (index == samples.Count) index--;
            return samples[index];
        }

        private void moveToList()
        {
            if (samples.Count == 0)
            {
                int sampleCount = samplesQ.Count;
                while(sampleCount-- > 0)
                {
                    double s;
                    samplesQ.TryDequeue(out s);
                    samples.Add(s);
                }
            }
            samples.Sort();
        }
    }
}
