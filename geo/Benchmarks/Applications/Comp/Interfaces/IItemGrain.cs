using Orleans;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Comp.Interfaces
{

    public interface IItemGrain : Orleans.IGrainWithIntegerKey
    {
        Task <Dictionary<int,int>> Read();

        Task Update(int client, int count);

        Task Deactivate();

        Task<Dictionary<int, int>> Subscribe(IItemListener listener);

        Task  UnSubscribe(IItemListener listener);

        Task Subscribe();

        Task UnSubscribe();
    }


}
