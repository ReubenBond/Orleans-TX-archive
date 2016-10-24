using Orleans;
using Orleans.Concurrency;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IItemListener: IGrainObserver
    {
        [AlwaysInterleave]
        void ReceiveResult(Dictionary<int, int> result);
    }
}
