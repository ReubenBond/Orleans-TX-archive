using Comp.Benchmarks;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IChirperClient
    {
        Task Initialize(string username, string[] users, Random random, ChirperParameters parameters);
        Task Start();
        void Stop();

        int GetActionStarted();
        int GetActionFinished();
        int GetActionFailed();

        Action<string> Tracer { get; set; }
    }

    public interface IMessageObserver : IGrainObserver
    {
        void ReceiveMessage(UserMessage msg);
    }

 


}
