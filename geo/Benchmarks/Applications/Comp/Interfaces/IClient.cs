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
    public interface IClient: IGrainWithStringKey
    {

        Task<Dictionary<int, int>> Initialize(
            int clientnumber,
            BaseParameters parameters,
            LatencyParameters lparameters,
            ThroughputParameters tparameters,
            IItemGrain[] deps
            );


        Task<Dictionary<int, int>> Read();

        Task<KeyValuePair<TimeSpan, TimeSpan>> Mutate(IItemGrain item);

        Task ContinuousMutation();

        Task ShutDown(bool isGrain);

        Task<int> GetReqStarted();
        Task<int> GetReqFinished();
        Task<int> GetReqFailed();

    }
}
