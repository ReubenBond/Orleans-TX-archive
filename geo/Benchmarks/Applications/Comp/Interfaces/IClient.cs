using Comp.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Orleans; 

namespace Comp.Benchmarks
{
    public interface IClient: IGrainWithIntegerKey
    {

        Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            bool runsInSilo,
            DepMode depmode,
            IItemGrain[] deps,
            TimeSpan pollperiod);

        Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item);

        Task ShutDown();

        //int Count { get; }
    }
}
