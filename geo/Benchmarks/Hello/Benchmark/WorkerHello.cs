using GeoBenchmarks.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#pragma warning disable 1998

namespace Hello.Benchmarks
{

    public class WorkerHello : IScenario, IScenarioWithDescriptiveName
    {
        public class Parameters : HelloParameters
        {
            public int numrobots;
            public int numreqs;

            public override IScenario CreateScenario()
            {
                return new WorkerHello() { parameters = this };
            }

            public override string ToString()
            {
                return string.Format("robots{0}x{1}", numrobots, numreqs);
            }
        }

        private Parameters parameters;

        public string Name { get { return parameters.ToString(); } }

        public int NumRobots { get { return parameters.numrobots; } }

        public async Task<string> ConductorScript(IConductorContext context, CancellationToken token)
        {
            var robotrequests = new Task<string>[parameters.numrobots];

            // repeat numreqs times
            for (int k = 0; k < parameters.numreqs; k++)
            {
                // start each robot
                for (int i = 0; i < parameters.numrobots; i++)
                    robotrequests[i] = context.RunRobot(i, k.ToString());

                // wait for all robots
                await Task.WhenAll(robotrequests);

                // check robot responses
                for (int i = 0; i < parameters.numrobots; i++)
                    Util.Assert(robotrequests[i].Result == k.ToString());
            }

            return "{ Result:\"ok\" }";
        }

        // each robot simply echoes the parameters
        public async Task<string> RobotScript(IRobotContext context, int robotnumber, string parameters)
        {

            // trace
            context.Trace("Robot " + robotnumber + " says hello");

            // echo
            return parameters;
        }

        
    }
}
