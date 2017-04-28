using GeoBenchmarks.Common;
using Hello.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using Newtonsoft.Json.Linq;
using Orleans;
using Newtonsoft.Json;

#pragma warning disable 1998

namespace Hello.Benchmarks
{

    public class TCPHello : IScenario
    {
        public class Parameters : HelloParameters
        {
            public int reps;

            public override IScenario CreateScenario()
            {
                return new TCPHello() { parameters = this };
            }

            public override string ToString()
            {
                return string.Format("tcphello{0}", reps);
            }
        }

        private Parameters parameters;

        public string Name { get { return parameters.ToString(); } } 

        public int NumRobots { get { return 2; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)    
        {
            var receiver = context.RunRobot(0);

            await Task.Delay(1000);

            var sender = context.RunRobot(1);

            await Task.WhenAll(sender, receiver);

            var rtts = JsonConvert.DeserializeObject<List<int>>(sender.Result);

            var receiver_count = int.Parse(receiver.Result);

            context.Trace(string.Format("sender:{0} \nreceiver:{1}", sender.Result, receiver.Result));

            if (rtts.Count() > 0)
            {
                rtts.Sort();
                var avg = rtts.Average();
                var min = rtts[0];
                var max = rtts[rtts.Count - 1];
                var p50 = rtts[getNearestRankForPercentile(rtts.Count(), 50)];
                var p90 = rtts[getNearestRankForPercentile(rtts.Count(), 90)];
                var p95 = rtts[getNearestRankForPercentile(rtts.Count(), 95)];

                string dist = string.Format("{{min:{0}, 50th:{1}, 90th:{2}, 95th:{3}, max:{4}}}", min * 0.001, p50 * 0.001, p90 * 0.001, p95 * 0.001, max * 0.001);

                context.Trace(string.Format("Latency in msec Average={0}", avg * 0.001));
                context.Trace(string.Format("Latency Distribution {0}", dist));
            }

            if  (rtts != null && rtts.Count == parameters.reps && receiver_count == parameters.reps)
               return "{ Result:\"ok\" }";
            else
              return "{ Result:\"error\" }";
        }

        public async Task<string> RobotScript(IRobotContext context, int workernumber, string arg)
        {
            var response = await ProcessRequest(workernumber, parameters.reps);

            return response;
        }

        public async Task<string> ProcessRequest(int nr, int reps)
        {
            if (nr == 1)
            {
                Thread.Sleep(100);
                var senderGrain = GrainClient.GrainFactory.GetGrain<ITCPSenderGrain>(0);
                Console.Write("Say Hello");
                return await senderGrain.SayHello(reps);
            }
            else
            {
                Console.Write("ListenMessages");
                var receiverGrain = GrainClient.GrainFactory.GetGrain<ITCPReceiverGrain>(0);
                return await receiverGrain.listenMessages();
            }
        }

        private int getNearestRankForPercentile(int size, float percentile)
        {
            if (percentile > 100)
            {
                percentile = 100;
            }
            else if (percentile < 0)
            {
                percentile = 0;
            }
            int rank = (int)(percentile * size / 100);
            if (rank > size)
            {
                rank = size;
            }
            return rank;
        }
  }
   


}
