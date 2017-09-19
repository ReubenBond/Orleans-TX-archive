using Comp.Benchmarks;
using GeoBenchmarks.Common.Templates;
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
        void Initialize(string username, 
            string[] users, Random random, ChirperParameters parameters, 
            Action<string> tracer, CancellationToken token, LoadRampTemplate.IThroughputRecorder recorder);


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
