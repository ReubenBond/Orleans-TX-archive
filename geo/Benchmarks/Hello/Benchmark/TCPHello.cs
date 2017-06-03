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
using System.Net;
using Orleans.Runtime;

#pragma warning disable 1998

namespace Hello.Benchmarks
{

    public class TCPHello : IScenario, IScenarioWithDescriptiveName
    {
        public class Parameters : HelloParameters
        {
            public int reps;

            public int port;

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

        private const int Port = 15001;

        private const int ReceiverRobot = 0;
        private const int SenderRobot = 1;

        public string Name { get { return parameters.ToString(); } } 

        public int NumRobots { get { return 2; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)    
        {
            // initalize the receiver
            var address = await context.RunRobot(ReceiverRobot, "init");

            context.Trace($"Receiver is listening on {address}:{parameters.port}");

            // get listener ready
            var receiver = context.RunRobot(ReceiverRobot, "listen");

            // wait a moment
            await Task.Delay(100);

            // start the test
            var sender = context.RunRobot(SenderRobot, address);

            // wait for all
            await Task.WhenAll(sender, receiver);

            var rtts = JsonConvert.DeserializeObject<List<int>>(sender.Result);

            var receiver_count = int.Parse(receiver.Result);

            context.Trace(string.Format("sender:{0} \nreceiver:{1}", sender.Result, receiver.Result));

            string dist = "{}";

            if (rtts.Count() > 0)
            {
                rtts.Sort();
                var avg = rtts.Average();
                var min = rtts[0];
                var max = rtts[rtts.Count - 1];
                var p50 = rtts[getNearestRankForPercentile(rtts.Count(), 50)];
                var p90 = rtts[getNearestRankForPercentile(rtts.Count(), 90)];
                var p95 = rtts[getNearestRankForPercentile(rtts.Count(), 95)];

                dist = string.Format("{{min:{0}, 50th:{1}, 90th:{2}, 95th:{3}, max:{4}}}", min * 0.001, p50 * 0.001, p90 * 0.001, p95 * 0.001, max * 0.001);

                context.Trace(string.Format("Latency in msec Average={0}", avg * 0.001));
                context.Trace(string.Format("Latency Distribution {0}", dist));
            }

            if  (rtts != null && rtts.Count == parameters.reps && receiver_count == parameters.reps)
               return dist;
            else
              return "{ Result:\"error\" }";
        }

        public Task<string> RobotScript(IRobotContext context, int workernumber, string arg)
        {
            switch (workernumber)
            {
                case SenderRobot:
                    {
                        var senderGrain = GrainClient.GrainFactory.GetGrain<ITCPSenderGrain>(0);
                        return senderGrain.SayHello(arg, parameters.port, parameters.reps);
                    }
                case ReceiverRobot:
                    {
                        var receiverGrain = GrainClient.GrainFactory.GetGrain<ITCPReceiverGrain>(0);
                        switch (arg)
                        {
                            case "init":
                                {
                                    return receiverGrain.Init(parameters.port);
                                }
                            case "listen":
                                {
                                    return receiverGrain.Listen();
                                }
                            default:
                                throw new OrleansException("invalid command");
                        }
                    }
                default:
                    throw new OrleansException("invalid worker");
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
