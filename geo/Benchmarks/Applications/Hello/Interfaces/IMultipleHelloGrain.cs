using Orleans;
using Orleans.Streams;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Hello.Interfaces
{   
    public interface IMultipleHelloGrain : IGrainWithIntegerKey
    {
        Task Hello(String msg);

        Task<String[]> GetTopMessagesAsync(bool syncGlobal);

        Task Subscribe(IMultipleHelloGrainObserver observer);

    }

    public interface IMultipleHelloGrainObserver : IGrainObserver
    {
        void OnChange();
    }
  
}
