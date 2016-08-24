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


        public static IEnumerable<IItemGrain> GetDependencies(BaseParameters parameters, Random random)
        {
            for (int i = 0; i < parameters.deps; i++)
            {
                var depkey = random.Next(parameters.items);
                var grainref = GrainClient.GrainFactory.GetGrain<IItemGrain>(parameters.randomseed + depkey);
                yield return grainref;
            }
        }

        private static void Merge(this Dictionary<int,int> a, Dictionary<int,int> b)
        {
            foreach (var kvp in b)
            {
                int existing;
                if (!a.TryGetValue(kvp.Key, out existing) || existing < kvp.Value)
                    a[kvp.Key] = kvp.Value;
            }
        }

        private static async Task<Dictionary<int, int>> ExecuteSequential(IEnumerable<IItemGrain> deps)
        {
            var results = new Dictionary<int, int>();
            foreach (var item in deps)
                results.Merge(await item.Read());
            return results;
        }

        private static async Task<Dictionary<int, int>> ExecuteParallel(IEnumerable<IItemGrain> deps)
        {
            var tasks = new List<Task<Dictionary<int,int>>>();
            foreach (var item in deps)
                tasks.Add(item.Read());
            await Task.WhenAll(tasks);
            var results = new Dictionary<int, int>();
            foreach (var t in tasks)
                results.Merge(t.Result);
            return results;
        }

        public static Task<Dictionary<int, int>> Execute(BaseParameters parameters, IEnumerable<IItemGrain> deps)
        {
            switch (parameters.depmode)
            {
                case DepMode.Sequential:
                    return ExecuteSequential(deps);
                case DepMode.Parallel:
                    return ExecuteParallel(deps);
                default:
                    throw new Util.AssertionException("unhandled dependency mode");
            }

        }

     
    }
}
