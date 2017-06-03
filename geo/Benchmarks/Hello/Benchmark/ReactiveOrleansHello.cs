using GeoBenchmarks.Common;
using Hello.Grains;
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

    public class ReactiveOrleansHello : IScenario, IScenarioWithDescriptiveName
    {
        public class Parameters : HelloParameters
        {
            public int numrobots;

            public bool poll;

            public override IScenario CreateScenario()
            {
                return new ReactiveOrleansHello() { parameters = this };
            }

            public override string ToString()
            {
                return  string.Format("reactive{0}x{1}", numrobots, poll ? "poll" : "observer");
            }
        }

        private Parameters parameters;

        public string Name => parameters.ToString();

        public int NumRobots { get { return parameters.numrobots; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            var grainnr = DateTime.UtcNow.GetHashCode();

            var workerrequests = new Task<string>[parameters.numrobots];
            for (int i = 0; i < parameters.numrobots; i++)
                workerrequests[i] = context.RunRobot(i, grainnr.ToString());

            await Task.WhenAll(workerrequests);

            return $"{{ Result:\"{string.Join(",", workerrequests.Select((t) => t.Result))}\" }}";
        }

        public async Task<string> RobotScript(IRobotContext context, int workernumber, string arg)
        {
            Task<string>[] requests = new Task<string>[parameters.numrobots];

            int grainnr = int.Parse(arg);

            context.Trace("started.");

            var response = "ok";

            var replicatedGrain = GrainClient.GrainFactory.GetGrain<IMultipleHelloGrain>(grainnr, typeof(SingleInstanceHelloGrain).FullName);

            if (context.RobotNumber > 0)
            {
                // wait for msg by previous robot
                response = await (parameters.poll ? WaitForMsgByPolling(replicatedGrain, context.RobotNumber, context.Trace)
                    : WaitForMsgBySubscription(replicatedGrain, context.RobotNumber, context.Trace));
            }

            if (response == "ok" && context.RobotNumber < parameters.numrobots)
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
            

            return "ok";
        }

    }

 

}
