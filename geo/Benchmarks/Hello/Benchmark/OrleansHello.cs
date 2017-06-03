using GeoBenchmarks.Common;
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

    public class OrleansHello : IScenario, IScenarioWithTracing, IScenarioWithDescriptiveName
    {

        public class Parameters : HelloParameters
        {
            public int numworkers;
            public int numreqs;

            public override IScenario CreateScenario()
            {
                return new OrleansHello() { parameters = this };
            }

            public override string ToString()
            {
                return string.Format("orleans{0}x{1}", numworkers, numreqs);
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
            Task[] tasks = new Task[parameters.numreqs];
            for (int i = 0; i < parameters.numreqs; i++)
                tasks[i] = ProcessRequest(parameters.numreqs * workernumber + i);

            await Task.WhenAll(tasks);

            return "ok";
        }

        public IEnumerable<KeyValuePair<string, Orleans.Runtime.Severity>> GetLogLevels()
        {
            yield return new KeyValuePair<string, Orleans.Runtime.Severity>("Orleans.GrainDirectory.LocalGrainDirectory", Orleans.Runtime.Severity.Verbose2);
            yield return new KeyValuePair<string, Orleans.Runtime.Severity>("MultiClusterOracle", Orleans.Runtime.Severity.Verbose3);
        }

        public async Task<string> ProcessRequest(int nr)
        {
            IHelloGrain helloGrain;

            //send to some grain.
            helloGrain = GrainClient.GrainFactory.GetGrain<IHelloGrain>(0);
            var response = await helloGrain.Hello(nr.ToString());
         
            Util.Assert(response == "Hello From Orleans #" + nr, "incorrect response");
            return response;
        }
    }

   

}
