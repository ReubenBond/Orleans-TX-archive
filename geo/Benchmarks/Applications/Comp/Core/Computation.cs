using Comp.Interfaces;
using GeoBenchmarks.Common;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public static class Computation
    {

        public static void Merge(this Dictionary<int, int> a, Dictionary<int, int> b)
        {
            foreach (var kvp in b)
            {
                int existing;
                if (!a.TryGetValue(kvp.Key, out existing) || existing < kvp.Value)
                    a[kvp.Key] = kvp.Value;
            }
        }

        public static string FormatUpdate(int clientnumber, int number)
        {
            return $"{clientnumber}-{number}";
        }
        public static string FormatTags(Dictionary<int,int> tags)
        {
            return string.Join(",", tags.Select(kvp => FormatUpdate(kvp.Key, kvp.Value)));
        }

    }
}
