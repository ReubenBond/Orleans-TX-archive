using Orleans;
using Orleans.Streams;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hello.Interfaces
{   
    public interface IReplicatedHelloGrain : IGrainWithIntegerKey
    {
        Task Hello(String msg);

        Task<String[]> GetTopMessagesAsync(bool syncGlobal);

        //Task<IViewStream<String[]>> GetTopMessagesStreamAsync();

        Task Subscribe(IReplicatedHelloGrainObserver observer);

    }

    public interface IReplicatedHelloGrainObserver : IGrainObserver
    {
        void OnChange();
    }
  
}
