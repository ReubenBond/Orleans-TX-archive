using Comp.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Benchmarks
{
    public interface IClient
    {

        Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            IEnumerable<IItemGrain> deps,
            Func<Task<Dictionary<int, int>>> computation,
            TimeSpan pollperiod,
            CancellationToken ctoken);

        Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item);

        int Count { get; }
    }
}
