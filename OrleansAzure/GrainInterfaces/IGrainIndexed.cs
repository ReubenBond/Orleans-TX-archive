using Orleans;
using Orleans.Concurrency;
using Orleans.Transactions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GrainInterfaces
{
    public interface IGrainIndexed : ITransactionalGrain
    {
        [ReadOnly]
        Task<long> GetValue();

        Task SetValue(long v);
    }
}
