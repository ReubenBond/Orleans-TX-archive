using GeoBenchmarks.Common;
using Hello.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orleans;
using Orleans.Streams;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#pragma warning disable 1998

namespace Hello.Benchmarks
{

    public class ReactiveOrleansHello : IScenario
    {
        public ReactiveOrleansHello(int numrobots, bool poll, bool usewebsocket)
        {
            this.numrobots = numrobots;
            this.poll = poll;
            this.usewebsocket = usewebsocket;
        }
        private int numrobots;
        private bool poll;
        private bool usewebsocket;

        public string Name
        {
            get
            {
                return string.Format("reactive{0}x{1}x{2}", numrobots,
poll ? "poll" : "stream", usewebsocket ? "ws" : "direct");
            }
        }

        public int NumRobots { get { return numrobots; } }

        public string JsonParameters
        {
            get
            {
                return JsonConvert.SerializeObject(new { select = Name });
            }
        }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            var grainnr = DateTime.UtcNow.GetHashCode();

            var workerrequests = new Task<string>[numrobots];
            for (int i = 0; i < numrobots; i++)
                workerrequests[i] = context.RunRobot(i, grainnr.ToString());

            await Task.WhenAll(workerrequests);

            return string.Join(",", workerrequests.Select((t) => t.Result));
        }

        public async Task<string> RobotScript(IRobotContext context, int workernumber, string parameters)
        {
            Task<string>[] requests = new Task<string>[numrobots];

            int grainnr = int.Parse(parameters);

            context.Trace("started.");

            var response = "ok";

            var replicatedGrain = GrainClient.GrainFactory.GetGrain<IMultipleHelloGrain>(grainnr);

            if (context.RobotNumber > 0)
            {
                // wait for msg by previous robot
                response = await (poll ? WaitForMsgByPolling(replicatedGrain, context.RobotNumber, context.Trace)
                    : WaitForMsgBySubscription(replicatedGrain, context.RobotNumber, context.Trace));
            }

            if (response == "ok" && context.RobotNumber < numrobots)
            {
                context.Trace("sending hello " + context.RobotNumber);
                await replicatedGrain.Hello(context.RobotNumber.ToString());
                context.Trace("sent hello " + context.RobotNumber);
            }

            return response;
        }

        private static async Task<string> WaitForMsgByPolling(IMultipleHelloGrain replicatedGrain, int robotnumber, Action<string> tracer)
        {
            while (true)
            {
                var msgs = (await replicatedGrain.GetTopMessagesAsync(false));

                if (msgs.Length > 0 && msgs[msgs.Length - 1] == (robotnumber - 1).ToString())
                {
                    tracer("current = " + string.Join(",", msgs) + " GO");
                    break;
                }

                tracer("current = " + string.Join(",", msgs) + " WAITING for " + (robotnumber - 1));

                await Task.Delay(50);
            }
            return "ok";
        }

        private static async Task<string> WaitForMsgBySubscription(IMultipleHelloGrain replicatedGrain, int robotnumber, Action<string> tracer)
        {            
            // TODO
            //      stream = await replicatedGrain.GetTopMessagesStreamAsync();

            //   await stream.SubscribeAsync(promise);

            //return await promise.Task;

            return "ok";
        }

    }

 

}
