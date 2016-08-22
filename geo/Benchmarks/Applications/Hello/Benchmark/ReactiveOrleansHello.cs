using GeoBenchmarks.Common;
using Hello.Interfaces;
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

        public string Name { get { return string.Format("reactive{0}x{1}x{2}", numrobots,
            poll ? "poll" : "stream", usewebsocket ? "ws" : "direct"); } }

        public int NumRobots { get { return numrobots; } }

        public string JsonParameters
        {
            get
            {
                return "{}";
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

            if (usewebsocket)
            {
                return await context.ServiceConnection(new ReactiveOrleansSocketRequest(numrobots, context.RobotNumber, poll, grainnr));
            }
            else
            {
                return await RobotScriptInternal(grainnr, context.RobotNumber, numrobots, poll, context.Trace);
            }
        }


        public string RobotServiceEndpoint(int workernumber)
        {
            return Config.GetDataCenter();
        }

        public static async Task<string> RobotScriptInternal(int grainnr, int robotnumber, int numrobots, bool poll, Action<string> tracer)
        {
            tracer("robot " + robotnumber + " started.");

            var response = "ok";

            var replicatedGrain = GrainClient.GrainFactory.GetGrain<IReplicatedHelloGrain>(grainnr);

            if (robotnumber > 0)
            {
                // wait for msg by previous robot
                response = await (poll ? WaitForMsgByPolling(replicatedGrain, robotnumber, tracer)
                    : WaitForMsgBySubscription(replicatedGrain, robotnumber, tracer));
            }

            if (response == "ok" && robotnumber < numrobots)
            {
                tracer("sending hello " + robotnumber);
                await replicatedGrain.Hello(robotnumber.ToString());
                tracer("sent hello " + robotnumber);
            }

            return response;
        }

        private static async Task<string> WaitForMsgByPolling(IReplicatedHelloGrain replicatedGrain, int robotnumber, Action<string> tracer)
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

        private static async Task<string> WaitForMsgBySubscription(IReplicatedHelloGrain replicatedGrain, int robotnumber, Action<string> tracer)
        {


            
            // TODO
            //      stream = await replicatedGrain.GetTopMessagesStreamAsync();

            //   await stream.SubscribeAsync(promise);

            //return await promise.Task;

            return "ok";
        }

    }


    public class ReactiveOrleansSocketRequest : ISocketRequest 
    {
        public ReactiveOrleansSocketRequest(int numrobots, int robotnumber, bool poll, int grainnr)
        {
            this.numrobots = numrobots;
            this.robotnumber = robotnumber;
            this.poll = poll;
            this.grainnr = grainnr;
        }

        private int numrobots; 
        private int robotnumber;
        private bool poll;
        private int grainnr;

        public string Signature
        {
            get { return "WS hello?command=reactive&numrobots=" + numrobots + "&robotnr=" + robotnumber + "&poll=" + poll + "&grainnr=" + grainnr; }
        }

        public async Task ProcessConnectionOnServer(ISocket socket)
        {
           
            Action<string> tracer = (string s) => System.Diagnostics.Trace.WriteLine(s);

            var response = await ReactiveOrleansHello.RobotScriptInternal(grainnr, robotnumber, numrobots, poll, tracer);
          
            await socket.Close(response);
        }


 
    

        public class ObserverAdapter : TaskCompletionSource<string>, IAsyncObserver<String[]>
        {
            public int robotnumber;
            public IReplicatedHelloGrain replicatedGrain;

            public async Task OnCompletedAsync()
            {
                TrySetResult("stream ended unexpectedly");
            }

            public async Task OnErrorAsync(Exception ex)
            {
               TrySetResult("error in stream: " + ex);
            }

            public async Task OnNextAsync(String[] msgs, StreamSequenceToken token = null)
            {
                if (msgs[msgs.Length - 1] == (robotnumber - 1).ToString())
                    TrySetResult("ok");
            }
        }


        public async Task ProcessMessageOnServer(ISocket socket, string message)
        {
            await socket.Close("error: no messages expected from client");
        }

        public async Task ProcessCloseOnServer(ISocket socket, string message)
        {
            await socket.Close("error: should have been closed by server");
        }

        public async Task<string> ProcessConnectionOnClient(ISocket socket)
        {
            return "connected";
        }

        public async Task<string> ProcessMessageOnClient(ISocket socket, string message)
        {
            return "error: expect no messages from server";
        }

        public async Task<string> ProcessCloseOnClient(ISocket socket, string message)
        {
            if (message == "ok")
                await socket.Close("ack");

            return message;
        }
    }

 

}
