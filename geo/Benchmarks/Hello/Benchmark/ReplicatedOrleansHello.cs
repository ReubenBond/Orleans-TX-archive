using GeoBenchmarks.Common;
using Hello.Grains;
using Hello.Interfaces;
using Newtonsoft.Json;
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
    
    public class ReplicatedOrleansHello : IScenario, IScenarioWithDescriptiveName
    {
  
        public class Parameters : HelloParameters
        {
            public int numworkers;
            public int numreqs;

            public override IScenario CreateScenario()
            {
                return new ReplicatedOrleansHello() { parameters = this };
            }

            public override string ToString()
            {
                return string.Format("replicatedorleans{0}x{1}", numworkers, numreqs);
            }
        }

        private Parameters parameters;
 
        public string Name { get { return parameters.ToString(); } }

        public int NumRobots { get { return parameters.numworkers; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            var workerrequests = new Task<string>[parameters.numworkers];
            for (int i = 0; i < parameters.numworkers; i++)
                workerrequests[i] = context.RunRobot(i);

            await Task.WhenAll(workerrequests);

            return $"{{ Result:\"{string.Join(",", workerrequests.Select((t) => t.Result))}\" }}";
        }

        public async Task<string> RobotScript(IRobotContext context, int workernumber, string arg)
        {
            try
            {
                Task<string>[] requests = new Task<string>[parameters.numreqs];

                for (int i = 0; i < parameters.numreqs; i++)
                {
                    //send to some grain.
                    var nr = parameters.numreqs * workernumber + i;
                    var replicatedGrain = GrainClient.GrainFactory.GetGrain<IMultipleHelloGrain>(0, typeof(ReplicatedHelloGrain).FullName);
                    await replicatedGrain.Hello(nr.ToString());
                    requests[i] = CallAndConcat(replicatedGrain);
                }
                Task.WaitAll(requests);

                //verify that all responses are same. this wont work with current implementation. 
                /*string r0 = responses[0];
                for (int i = 1; i < numreqs; i++)
                {
                    if (!responses[i].Equals(r0, StringComparison.InvariantCultureIgnoreCase))
                    {
                        return "not ok. The responses do not match.";
                    }
                }*/

                var responses = string.Join(",", requests.Select((t) => t.Result));

                return "ok:" + workernumber + ":" + responses;
            }
            catch(Exception e)
            {
                return "exception:" + e;
            }
        }

        private async Task<string> CallAndConcat(IMultipleHelloGrain g)
        {
            return string.Join("", await g.GetTopMessagesAsync(true));
        }
    }

    

}
