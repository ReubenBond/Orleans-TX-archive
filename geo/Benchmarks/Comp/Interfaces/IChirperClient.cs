using Comp.Benchmarks;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Comp.Interfaces
{
    public interface IChirperClient
    {
        void Initialize(string username, string[] users, Random random, ChirperParameters parameters, Action<string> tracer, CancellationToken token);


        int GetActionStarted();
        int GetActionFinished();
        int GetActionFailed();


        Task Task { get;}
    }

    public interface IMessageObserver : IGrainObserver
    {
        void ReceiveMessage(UserMessage msg);
    }

    public interface ITimelineObserver : IGrainObserver
    {
        void ReceiveTimeline(Timeline timeline);
    }




}
