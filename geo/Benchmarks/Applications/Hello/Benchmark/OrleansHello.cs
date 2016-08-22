using GeoBenchmarks.Common;
using Hello.Interfaces;
using Newtonsoft.Json.Linq;
using Orleans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

#pragma warning disable 1998

namespace Hello.Benchmarks
{

    public class OrleansHello : IScenario
    {
        public OrleansHello(int numrobots, int numreqs)
        {
            this.numworkers = numrobots;
            this.numreqs = numreqs;
        }
        private int numworkers;
        private int numreqs;

        public string Name { get { return string.Format("orleans{0}x{1}", numworkers, numreqs); } }

        public int NumRobots { get { return numworkers; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            var workerrequests = new Task<string>[numworkers];
            for (int i = 0; i < numworkers; i++)
                workerrequests[i] = context.RunRobot(i);

            await Task.WhenAll(workerrequests);

            return string.Join(",", workerrequests.Select((t) => t.Result));
        }

        public async Task<string> RobotScript(IRobotContext context, int workernumber, string parameters)
        {
                Task[] tasks = new Task[numreqs];
                for (int i = 0; i < numreqs; i++)
                    tasks[i] = context.ServiceRequest(new OrleansHelloRequest(numreqs * workernumber + i));

                await Task.WhenAll(tasks);
                return "ok";
        }

        public string JsonParameters
        {
            get
            {
                return "{}";
            }
        }


        public string RobotServiceEndpoint(int workernumber)
        {
            return Config.GetDataCenter();
        }
    }

    public class OrleansHelloRequest : ISimpleRequest
    {
        public OrleansHelloRequest(int nr)
        {
            this.nr = nr;
        }

        private int nr;

        public async Task<string> ProcessRequestOnServer()
        {
            IHelloGrain helloGrain;
            
            //send to some grain.
                helloGrain = GrainClient.GrainFactory.GetGrain<IHelloGrain>(0);
                return await helloGrain.Hello(nr.ToString());
        }

        public async Task<string> ProcessResponseOnClient(string response)
        {
            Util.Assert(response == "Hello From Orleans #" + nr, "incorrect response");
            return response;
        }

        public async Task ProcessErrorResponseOnClient(int statuscode, string response)
        {
            Util.Fail("Unexpected error message");
        }
    }

}
